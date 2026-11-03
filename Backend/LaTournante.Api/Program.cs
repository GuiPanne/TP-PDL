using LaTournante.Api.Data;
using LaTournante.Api.Services;
using LaTournante.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TournamentExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IHealthService, HealthService>();
builder.Services.AddScoped<IOpenTournamentService, OpenTournamentService>();
builder.Services.AddScoped<IUserTournamentService, UserTournamentService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TournamentDrawBuilder>();
builder.Services.AddScoped<ITournamentCreationService, TournamentCreationService>();
builder.Services.AddScoped<ITournamentGenerationService, TournamentGenerationService>();
builder.Services.AddScoped<TournamentMatchWriter>();
builder.Services.AddScoped<TournamentStore>();
builder.Services.AddScoped<ITournamentRunService, TournamentRunService>();
builder.Services.AddScoped<IMatchResultService, MatchResultService>();

var app = builder.Build();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
