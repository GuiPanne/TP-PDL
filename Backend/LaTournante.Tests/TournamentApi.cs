using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaTournante.Tests;

internal sealed class TournamentApi(bool seedStatus = true) : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    internal HttpClient Client()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(ConfigureDatabase);
    }

    private void ConfigureDatabase(IServiceCollection services)
    {
        services.RemoveAll<DbContextOptions<AppDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

        _connection.Open();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        dbContext.Database.EnsureCreated();
        SeedDatabase(dbContext);
    }

    private void SeedDatabase(AppDbContext dbContext)
    {
        if (seedStatus)
        {
            dbContext.TournamentStatuses.Add(new TournamentStatus { Id = 17, Label = "Inscriptions ouvertes" });
        }

        dbContext.TournamentStatuses.Add(new TournamentStatus { Id = 23, Label = "En cours" });
        dbContext.TournamentStatuses.Add(new TournamentStatus { Id = 31, Label = "Terminé" });
        dbContext.Set<TournamentPlayer>().AddRange(Enumerable.Range(1, 32).Select(playerId => new TournamentPlayer
        {
            Id = playerId,
            Pseudo = $"Joueur {playerId}"
        }));

        dbContext.SaveChanges();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
