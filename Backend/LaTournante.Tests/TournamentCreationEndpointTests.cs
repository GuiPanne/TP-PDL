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
    internal static Dictionary<string, object?> Payload(int count = 16, bool groups = true, bool losers = false, int[]? players = null) => new()
    {
        ["name"] = "Mega Smash Cup", ["description"] = null,
        ["startsAt"] = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-ddTHH:mm"), ["endsAt"] = null,
        ["playerCount"] = count, ["hasGroups"] = groups,
        ["groupCount"] = groups ? 3 : null, ["qualifiedPerGroup"] = groups ? 2 : null,
        ["hasLosersBracket"] = losers, ["playerIds"] = players,
        ["qualifierCount"] = 999, ["bracketSize"] = 999, ["byeCount"] = 999,
        ["bracketTypes"] = new[] { "invalid" }, ["statusLabel"] = "Inscriptions ouvertes", ["isFinished"] = true
    };

    internal static async Task<CreatedTournamentResponse> Create(HttpClient client, Dictionary<string, object?> payload)
    {
        using var response = await client.PostAsJsonAsync("/api/tournaments", payload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedTournamentResponse>())!;
    }

    [Fact]
    public async Task Post_AcceptsFrontContract_RecalculatesByesAndDefersMatches()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var payload = Payload(losers: true);
        var result = await Create(client, payload);
        Assert.Equal(6, result.QualifierCount);
        Assert.Equal(8, result.BracketSize);
        Assert.Equal(2, result.ByeCount);
        Assert.False(result.IsFinished);
        Assert.Equal("Inscriptions ouvertes", result.StatusLabel);
        Assert.Equal(new[] { "Winner Bracket", "Loser Bracket" }, result.BracketTypes);
        Assert.Equal(new[] { "Poule A", "Poule B", "Poule C" }, result.Groups.Select(x => x.Name));
        Assert.All(result.Groups, x => Assert.Empty(x.Matches));
        Assert.All(result.Brackets, x => Assert.Empty(x.Matches));
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tournament = await db.Tournaments.SingleAsync();
        Assert.Equal(DateTime.Parse((string)payload["startsAt"]!), tournament.StartsAt);
        Assert.Equal(17, tournament.StatusId); // Le statut est retrouvé par son libellé, jamais par une constante d'id.
        Assert.Equal(0, await db.Set<TournamentMatch>().CountAsync());
        var open = await client.GetFromJsonAsync<List<OpenTournamentResponse>>("/api/tournaments/open");
        Assert.Contains(open!, x => x.Id == result.Id);
    }

    [Theory]
    [InlineData("blank-name")]
    [InlineData("long-name")]
    [InlineData("long-description")]
    [InlineData("missing-count")]
    [InlineData("small-count")]
    [InlineData("large-count")]
    [InlineData("fractional-count")]
    [InlineData("missing-start")]
    [InlineData("past-start")]
    [InlineData("invalid-start")]
    [InlineData("end-before-start")]
    [InlineData("too-many-groups")]
    [InlineData("invalid-qualifiers")]
    [InlineData("one-qualifier")]
    [InlineData("disabled-groups")]
    [InlineData("duplicate")]
    [InlineData("unknown-player")]
    [InlineData("wrong-status")]
    public async Task Post_InvalidInputReturns400WithoutPartialCreation(string problem)
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var payload = Payload();
        switch (problem)
        {
            case "blank-name": payload["name"] = " "; break;
            case "long-name": payload["name"] = new string('x', 51); break;
            case "long-description": payload["description"] = new string('x', 101); break;
            case "missing-count": payload.Remove("playerCount"); break;
            case "small-count": payload["playerCount"] = 1; break;
            case "large-count": payload["playerCount"] = 513; break;
            case "fractional-count": payload["playerCount"] = 2.5; break;
            case "missing-start": payload.Remove("startsAt"); break;
            case "past-start": payload["startsAt"] = DateTimeOffset.UtcNow.AddDays(-1); break;
            case "invalid-start": payload["startsAt"] = "not-a-date"; break;
            case "end-before-start": payload["endsAt"] = DateTimeOffset.UtcNow; break;
            case "too-many-groups": payload["groupCount"] = 9; break;
            case "invalid-qualifiers": payload["qualifiedPerGroup"] = 5; break;
            case "one-qualifier": payload["groupCount"] = 1; payload["qualifiedPerGroup"] = 1; break;
            case "disabled-groups": payload["hasGroups"] = false; break;
            case "duplicate": payload["playerIds"] = new[] { 1, 1 }; break;
            case "unknown-player": payload["playerIds"] = new[] { 1, 999 }; break;
            case "wrong-status": payload["statusLabel"] = "Terminé"; break;
        }
        using var response = await client.PostAsJsonAsync("/api/tournaments", payload);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.Tournaments.CountAsync());
        Assert.Equal(0, await db.Set<TournamentGroup>().CountAsync());
        Assert.Equal(0, await db.Set<TournamentBracket>().CountAsync());
    }

    [Fact]
    public async Task Post_DescriptionOf100CharactersIsAccepted()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var payload = Payload();
        payload["description"] = new string('x', 100);
        Assert.Equal(100, (await Create(client, payload)).Description!.Length);
    }

    [Fact]
    public async Task Post_MissingInitialStatusReturns409()
    {
        using var api = new TournamentApi(seedStatus: false);
        using var client = api.Client();
        using var response = await client.PostAsJsonAsync("/api/tournaments", Payload());
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_DatabaseFailureRollsBackTournamentGroupsAndParticipants()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_bracket BEFORE INSERT ON arbre BEGIN SELECT RAISE(ABORT, 'test failure'); END;");
        }
        using var response = await client.PostAsJsonAsync("/api/tournaments", Payload(players: [1, 2]));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        using var checkScope = api.Services.CreateScope();
        var check = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await check.Tournaments.CountAsync());
        Assert.Equal(0, await check.TournamentParticipants.CountAsync());
        Assert.Equal(0, await check.Set<TournamentGroup>().CountAsync());
    }
}

public sealed class TournamentGenerationEndpointTests
{
    [Fact]
    public async Task Start_SixPlayersPersistsResolvedByesAndAdvancesSeedsOneAndTwo()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var created = await TournamentCreationEndpointTests.Create(client,
            TournamentCreationEndpointTests.Payload(6, false, true, [1, 2, 3, 4, 5, 6]));
        using var response = await client.PostAsync($"/api/tournaments/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var draw = (await response.Content.ReadFromJsonAsync<GeneratedTournamentResponse>())!;
        var winner = draw.Brackets.Single(x => x.Type == "Winner Bracket");
        var byes = winner.Matches.Where(x => x.IsBye).ToArray();
        Assert.Equal(2, byes.Length);
        Assert.All(byes, x => Assert.True(x.IsResolved));
        Assert.Equal(new int?[] { 1, 2 }, byes.Select(x => (x.SlotOne ?? x.SlotTwo)!.PlayerId).Order());
        var byeIds = byes.Select(x => x.Id).ToArray();
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.Set<LoserRoute>().AnyAsync(x => byeIds.Contains(x.SourceMatchId)));
        foreach (var id in byeIds)
        {
            var bye = await db.Set<TournamentMatch>().Include(x => x.Players).SingleAsync(x => x.Id == id);
            var player = Assert.Single(bye.Players);
            Assert.Null(player.Score);
            Assert.True(bye.PlayerOneWon == true || bye.PlayerTwoWon == true);
            var route = await db.Set<WinnerRoute>().Include(x => x.Target).ThenInclude(x => x.Players).SingleAsync(x => x.SourceMatchId == id);
            Assert.Contains(route.Target.Players, x => x.UserId == player.UserId && x.Slot == (route.Slot == "slot_1" ? 1 : 2));
        }
        var count = await db.Set<TournamentMatch>().CountAsync();
        using var repeated = await client.PostAsync($"/api/tournaments/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(count, await db.Set<TournamentMatch>().CountAsync());
        Assert.All(draw.Brackets.Single(x => x.Type == "Loser Bracket").Matches,
            x => Assert.True(!x.IsBye && x.SlotOne is not null && x.SlotTwo is not null));
    }

    [Fact]
    public async Task Start_RequiresCompleteRegistration_AndRollsBackOnWriteFailure()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var missing = await TournamentCreationEndpointTests.Create(client, TournamentCreationEndpointTests.Payload(6, false));
        using var incomplete = await client.PostAsync($"/api/tournaments/{missing.Id}/start", null);
        Assert.Equal(HttpStatusCode.Conflict, incomplete.StatusCode);
        var full = await TournamentCreationEndpointTests.Create(client,
            TournamentCreationEndpointTests.Payload(6, false, false, [1, 2, 3, 4, 5, 6]));
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_match BEFORE INSERT ON combat BEGIN SELECT RAISE(ABORT, 'test failure'); END;");
        }
        using var failed = await client.PostAsync($"/api/tournaments/{full.Id}/start", null);
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        using var checkScope = api.Services.CreateScope();
        var check = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await check.Set<TournamentMatch>().CountAsync());
        Assert.Equal(17, (await check.Tournaments.SingleAsync(x => x.Id == full.Id)).StatusId);
    }

    [Fact]
    public async Task Pools_RequireResults_ThenSeedWinnersByResultsBeforeRunnersUp()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var created = await TournamentCreationEndpointTests.Create(client,
            TournamentCreationEndpointTests.Payload(12, true, true, Enumerable.Range(1, 12).ToArray()));
        using var start = await client.PostAsync($"/api/tournaments/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var pools = (await start.Content.ReadFromJsonAsync<GeneratedTournamentResponse>())!;
        Assert.Equal("groups", pools.Phase);
        Assert.All(pools.Brackets, x => Assert.Empty(x.Matches));
        Assert.All(pools.Groups, x => Assert.Equal(6, x.Matches.Count));
        using var pending = await client.PostAsync($"/api/tournaments/{created.Id}/bracket", null);
        Assert.Equal(HttpStatusCode.Conflict, pending.StatusCode);
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var groups = await db.Set<TournamentGroup>().OrderBy(x => x.Id).Include(x => x.Matches).ThenInclude(x => x.Players).ToListAsync();
            var champions = new[] { 6, 5, 4 }; // Seeds initiaux moins bons, mais meilleurs résultats dans chaque poule.
            var margins = new[] { 1, 4, 3 };
            for (var index = 0; index < groups.Count; index++)
            foreach (var match in groups[index].Matches)
            {
                var slots = match.Players.OrderBy(x => x.Slot).ToArray();
                var winnerId = slots.Any(x => x.UserId == champions[index]) ? champions[index] : slots.Min(x => x.UserId);
                match.PlayerOneWon = slots[0].UserId == winnerId;
                match.PlayerTwoWon = slots[1].UserId == winnerId;
                foreach (var player in slots)
                    player.Score = player.UserId == winnerId ? (winnerId == champions[index] ? margins[index] : 1) : 0;
            }
            await db.SaveChangesAsync();
        }
        using var generated = await client.PostAsync($"/api/tournaments/{created.Id}/bracket", null);
        Assert.Equal(HttpStatusCode.OK, generated.StatusCode);
        var draw = (await generated.Content.ReadFromJsonAsync<GeneratedTournamentResponse>())!;
        var byes = draw.Brackets.Single(x => x.Type == "Winner Bracket").Matches.Where(x => x.IsBye).ToArray();
        Assert.Equal(2, byes.Length);
        Assert.Equal(new int?[] { 4, 5 }, byes.Select(x => (x.SlotOne ?? x.SlotTwo)!.PlayerId).Order());
        using var again = await client.PostAsync($"/api/tournaments/{created.Id}/bracket", null);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var second = (await again.Content.ReadFromJsonAsync<GeneratedTournamentResponse>())!;
        Assert.Equal(draw.Brackets.SelectMany(x => x.Matches).Select(x => x.Id),
            second.Brackets.SelectMany(x => x.Matches).Select(x => x.Id));
    }
}

internal sealed class TournamentApi(bool seedStatus = true) : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    internal HttpClient Client() => CreateClient(new() { BaseAddress = new Uri("https://localhost") });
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
            if (seedStatus) db.TournamentStatuses.Add(new() { Id = 17, Label = "Inscriptions ouvertes" });
            db.TournamentStatuses.Add(new() { Id = 23, Label = "En cours" });
            db.Set<TournamentPlayer>().AddRange(Enumerable.Range(1, 32).Select(id => new TournamentPlayer { Id = id, Pseudo = $"Joueur {id}" }));
            db.SaveChanges();
        });
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
