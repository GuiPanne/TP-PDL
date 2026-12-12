using System.Text;
using LaTournante.Api.Data;
using LaTournante.Api.Services;
using LaTournante.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Bouton « Authorize » dans Swagger : coller le jeton renvoyé par /api/auth/login.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Jeton renvoyé par /api/auth/login ou /api/auth/register."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TournamentExceptionHandler>();
builder.Services.AddExceptionHandler<AuthExceptionHandler>();

// Authentification par jeton JWT. Le secret (Jwt:Key) doit être fourni : l'API refuse de démarrer sans lui.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .Validate(jwt => jwt.Key.Length >= JwtOptions.MinKeyLength,
        $"Jwt:Key doit faire au moins {JwtOptions.MinKeyLength} caractères (variable d'environnement Jwt__Key).")
    .ValidateOnStart();
builder.Services.AddOptions<PasswordHashingOptions>().Bind(builder.Configuration.GetSection("PasswordHashing"));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
// Réglage différé : il lit les options au premier usage, pas au démarrage de la configuration.
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IHealthService, HealthService>();
builder.Services.AddScoped<ITournamentQueryService, TournamentQueryService>();
builder.Services.AddScoped<IUserTournamentService, UserTournamentService>();
builder.Services.AddScoped<IGameService, GameService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TournamentDrawBuilder>();
builder.Services.AddScoped<ITournamentCreationService, TournamentCreationService>();
builder.Services.AddScoped<ITournamentGenerationService, TournamentGenerationService>();
builder.Services.AddScoped<ITournamentRegistrationService, TournamentRegistrationService>();
builder.Services.AddScoped<IFictionalPlayerService, FictionalPlayerService>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<ITournamentAccessService, TournamentAccessService>();
builder.Services.AddScoped<TournamentMatchWriter>();
builder.Services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
