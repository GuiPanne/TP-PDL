using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaTournante.Tests;

public sealed class TournamentCreationEndpointTests
{
    [Fact]
    public async Task Post_FormPayloadWithoutRegisteredPlayers_PersistsSeedPlacesAndCalculatesServerFields()
    {
        using var factory = new CreationApi();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/api/tournaments", new
        {
            name = "N", startsAt = DateTimeOffset.UtcNow.AddDays(1), playerCount = 8,
            hasGroups = true, groupCount = 2, qualifiedPerGroup = 2, hasLosersBracket = true,
            qualifierCount = 999, bracketSize = 999, byeCount = 999, bracketTypes = new[] { "invalid" },
            statusLabel = "Terminé", isFinished = true
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<CreatedTournamentResponse>())!;
        Assert.Equal(8, result.PlayerCount);
        Assert.Empty(result.Players);
        Assert.Equal(8, result.Seeds.Count);
        Assert.All(result.Seeds, seed => Assert.Null(seed.PlayerId));
        Assert.Equal("Inscriptions ouvertes", result.Status);
        Assert.Equal(2, result.Groups.Count);
        Assert.Equal(7, result.Brackets.Sum(bracket => bracket.Matches.Count));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False((await db.Tournaments.SingleAsync()).IsFinished);
        Assert.Equal(8, await db.Set<TournamentSeed>().CountAsync());
        Assert.Equal(24, await db.Set<SeedRoute>().CountAsync());
        Assert.Equal(0, await db.Set<MatchPlayer>().CountAsync());
        Assert.Equal(0, await db.TournamentParticipants.CountAsync());
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(513, 0)]
    [InlineData(2, 3)]
    public async Task Post_InvalidCapacity_IsRejected(int playerCount, int registeredCount)
    {
        using var factory = new CreationApi();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/api/tournaments", new
        {
            name = "Test", startsAt = DateTimeOffset.UtcNow.AddDays(1), playerCount,
            playerIds = Enumerable.Range(1, registeredCount).ToArray()
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_PersistsCompleteGroupsAndDoubleEliminationGraph()
    {
        using var factory = new CreationApi();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/api/tournaments", Request(hasGroups: true, hasLosersBracket: true));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<CreatedTournamentResponse>())!;
        Assert.Equal(8, result.Players.Count);
        Assert.Equal(2, result.Groups.Count);
        Assert.Equal(3, result.Brackets.Count);
        Assert.All(result.Groups, group => Assert.Equal(6, group.Matches.Count));
        Assert.Equal(7, result.Brackets.Sum(bracket => bracket.Matches.Count));
        Assert.Single(result.Brackets.SelectMany(bracket => bracket.Matches), match => match.IsConditional);
        Assert.All(result.Players, player => Assert.True(player.Seed >= 1));
        Assert.Equal(DateTimeKind.Unspecified, result.StartsAt!.Value.Kind);
        using var details = await client.GetAsync($"/api/tournaments/{result.Id}");
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        var open = await client.GetFromJsonAsync<List<OpenTournamentResponse>>("/api/tournaments/open");
        Assert.Contains(open!, item => item.Id == result.Id);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Tournaments.CountAsync());
        Assert.Equal(8, await db.TournamentParticipants.CountAsync());
        Assert.Equal(8, await db.Set<GroupPlayer>().CountAsync());
        Assert.Equal(4, await db.Set<GroupQualificationRoute>().CountAsync());
        Assert.Equal(19, await db.Set<TournamentMatch>().CountAsync());
        Assert.Equal(7, await db.Set<BracketMatch>().CountAsync());
        Assert.Equal(3, await db.Set<TournamentBracket>().CountAsync());
        Assert.Equal(24, await db.Set<MatchPlayer>().CountAsync());
        Assert.True(await db.Set<LoserRoute>().AnyAsync());
        Assert.Equal("Jeu test", (await db.Tournaments.SingleAsync()).Game);
    }

    [Fact]
    public async Task Post_SingleEliminationWithExemptions_CreatesOnlyNecessaryMatches()
    {
        using var factory = new CreationApi();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/api/tournaments", new
        {
            name = "Tournoi à cinq", startsAt = DateTimeOffset.UtcNow.AddDays(1),
            playerIds = new[] { 1, 2, 3, 4, 5 }, hasGroups = false, hasLosersBracket = false, isPublic = false
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<CreatedTournamentResponse>())!;
        Assert.Empty(result.Groups);
        var bracket = Assert.Single(result.Brackets);
        Assert.Equal(4, bracket.Matches.Count);
        using var details = await client.GetAsync($"/api/tournaments/{result.Id}");
        Assert.Equal(HttpStatusCode.NotFound, details.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<OpenTournamentResponse>>("/api/tournaments/open"))!);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await db.Set<LoserRoute>().ToListAsync());
        Assert.Empty(await db.Set<GroupQualificationRoute>().ToListAsync());
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("unknown-player")]
    [InlineData("past-date")]
    [InlineData("end-before-start")]
    [InlineData("late-registration")]
    [InlineData("invalid-groups")]
    [InlineData("invalid-qualifiers")]
    [InlineData("disabled-groups")]
    [InlineData("blank-name")]
    public async Task Post_InvalidRequest_IsRejectedWithoutPartialCreation(string error)
    {
        using var factory = new CreationApi();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var now = DateTimeOffset.UtcNow;
        using var response = await client.PostAsJsonAsync("/api/tournaments", new
        {
            name = error == "blank-name" ? "   " : "Tournoi test",
            startsAt = error == "past-date" ? now.AddDays(-1) : now.AddDays(1),
            endsAt = error == "end-before-start" ? now : now.AddDays(2),
            registrationClosesAt = error == "late-registration" ? now.AddDays(3) : now,
            playerIds = error == "duplicate" ? new[] { 1, 2, 3, 4, 5, 6, 7, 7 } : error == "unknown-player" ? new[] { 1, 2, 3, 4, 5, 6, 7, 999 } : Enumerable.Range(1, 8).ToArray(),
            hasGroups = error != "disabled-groups",
            groupCount = error == "invalid-groups" ? 5 : 2,
            qualifiedPerGroup = error == "invalid-qualifiers" ? 4 : 2
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.Tournaments.CountAsync());
        Assert.Equal(0, await db.Set<TournamentMatch>().CountAsync());
    }

    [Fact]
    public async Task Post_MissingInitialStatus_ReturnsConflict()
    {
        using var factory = new CreationApi(seedStatus: false);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/api/tournaments", Request(false, false));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_DatabaseFailure_RollsBackEntireGraph()
    {
        using var factory = new CreationApi();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_match BEFORE INSERT ON combat BEGIN SELECT RAISE(ABORT, 'test failure'); END;");
        }
        using var response = await client.PostAsJsonAsync("/api/tournaments", Request(true, true));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        using var checkScope = factory.Services.CreateScope();
        var check = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await check.Tournaments.CountAsync());
        Assert.Equal(0, await check.TournamentParticipants.CountAsync());
        Assert.Equal(0, await check.Set<TournamentGroup>().CountAsync());
        Assert.Equal(0, await check.Set<TournamentMatch>().CountAsync());
    }

    private static object Request(bool hasGroups, bool hasLosersBracket) => new
    {
        name = "Tournoi test", description = "Description", startsAt = DateTimeOffset.UtcNow.AddDays(1),
        endsAt = DateTimeOffset.UtcNow.AddDays(2), game = "Jeu test", playerIds = Enumerable.Range(1, 8).ToArray(),
        hasGroups, groupCount = hasGroups ? (int?)2 : null,
        qualifiedPerGroup = hasGroups ? (int?)2 : null, hasLosersBracket
    };

    private sealed class CreationApi(bool seedStatus = true) : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                _connection.Open();
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
                using var provider = services.BuildServiceProvider();
                using var scope = provider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.EnsureCreated();
                if (seedStatus) db.TournamentStatuses.Add(new() { Label = "Inscriptions ouvertes" });
                db.Set<TournamentPlayer>().AddRange(Enumerable.Range(1, 8).Select(id => new TournamentPlayer { Id = id, Pseudo = $"Joueur {id}" }));
                db.SaveChanges();
            });
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) _connection.Dispose();
        }
    }
}
