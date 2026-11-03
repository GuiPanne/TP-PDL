using LaTournante.Api.Data;
using LaTournante.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IHealthService, HealthService>();
builder.Services.AddScoped<IOpenTournamentService, OpenTournamentService>();
builder.Services.AddScoped<IUserTournamentService, UserTournamentService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TournamentDrawBuilder>();
builder.Services.AddScoped<ITournamentCreationService, TournamentCreationService>();
builder.Services.AddScoped<ITournamentGenerationService, TournamentGenerationService>();

var app = builder.Build();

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
