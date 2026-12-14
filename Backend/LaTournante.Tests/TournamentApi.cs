using LaTournante.Api.Data;
using System.Net.Http.Headers;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.Services;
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

    /// <summary>Secret de signature des jetons dans les tests (32 caractères minimum).</summary>
    internal const string JwtKey = "cle-de-test-uniquement-0123456789-abcdef";

    /// <summary>Jeu présent en base dans chaque test, utilisé par le corps de création par défaut.</summary>
    internal const int GameId = 5;
    internal const string GameName = "Street Fighter 6";

    /// <summary>Client sans jeton : un visiteur anonyme.</summary>
    internal HttpClient Client()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    /// <summary>Client connecté en administrateur (les routes de création, de lancement et de tableau l'exigent).</summary>
    internal HttpClient AdminClient() => ClientFor(SeedUser("Admin Test", isAdmin: true));

    /// <summary>Client connecté en simple joueur.</summary>
    internal HttpClient UserClient() => ClientFor(SeedUser("Joueur Test"));

    /// <summary>Client portant le jeton de connexion de cet utilisateur.</summary>
    internal HttpClient ClientFor(User user)
    {
        using var scope = Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>().Create(user);

        var client = Client();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        return client;
    }

    /// <summary>Ajoute un compte en base. Un hash explicite remplace celui du mot de passe (hash factice, par exemple).</summary>
    internal User SeedUser(
        string pseudo,
        string password = "MotDePasse123",
        bool isAdmin = false,
        bool isGuest = false,
        string? email = null,
        string? passwordHash = null)
    {
        using var scope = Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = new User
        {
            Pseudo = pseudo,
            Email = email ?? $"{pseudo.Replace(' ', '.').ToLowerInvariant()}@example.com",
            PasswordHash = passwordHash ?? hasher.Hash(password),
            IsAdmin = isAdmin,
            IsGuest = isGuest
        };
        dbContext.Users.Add(user);
        dbContext.SaveChanges();
        return user;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(ConfigureDatabase);
    }

    private void ConfigureDatabase(IServiceCollection services)
    {
        // Secret fixe pour les jetons, et coût bcrypt minimal pour que les tests restent rapides.
        services.PostConfigure<JwtOptions>(jwt => jwt.Key = JwtKey);
        services.PostConfigure<PasswordHashingOptions>(hashing => hashing.WorkFactor = 4);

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
        dbContext.Games.Add(new Game { Id = GameId, Name = GameName });
        dbContext.Games.Add(new Game { Id = 6, Name = "Overwatch 2" });
        dbContext.Set<User>().AddRange(Enumerable.Range(1, 32).Select(playerId => new User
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
