using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Tests;

public sealed class TournamentCreationEndpointTests
{
    internal static Dictionary<string, object?> Payload(
        int count = 16,
        bool groups = true,
        bool losers = false,
        int[]? players = null) => new()
    {
        ["name"] = "Mega Smash Cup",
        ["description"] = null,
        ["startsAt"] = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-ddTHH:mm"),
        ["endsAt"] = null,
        ["playerCount"] = count,
        ["gameId"] = TournamentApi.GameId,
        ["hasGroups"] = groups,
        ["groupCount"] = groups ? 3 : null,
        ["qualifiedPerGroup"] = groups ? 2 : null,
        ["hasLosersBracket"] = losers,
        ["playerIds"] = players,
        ["qualifierCount"] = 999,
        ["bracketSize"] = 999,
        ["byeCount"] = 999,
        ["bracketTypes"] = new[] { "invalid" },
        ["statusLabel"] = "Inscriptions ouvertes",
        ["isFinished"] = true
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
        using var client = api.AdminClient();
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
        var all = await client.GetFromJsonAsync<List<TournamentDetailsResponse>>("/api/tournaments");
        Assert.Contains(all!, x => x.Id == result.Id && x.Status == "Inscriptions ouvertes");
    }

    [Fact]
    public async Task Post_LinksTheChosenGame_AndListAndDetailsExposeIt()
    {
        using var api = new TournamentApi();
        using var client = api.AdminClient();
        var result = await Create(client, Payload());

        Assert.Equal(TournamentApi.GameId, result.GameId);
        Assert.Equal(TournamentApi.GameName, result.Game);

        var details = await client.GetFromJsonAsync<TournamentDetailsResponse>($"/api/tournaments/{result.Id}");
        Assert.Equal(TournamentApi.GameId, details!.GameId);
        Assert.Equal(TournamentApi.GameName, details.Game);

        var all = await client.GetFromJsonAsync<List<TournamentDetailsResponse>>("/api/tournaments");
        Assert.Contains(all!, x => x.Id == result.Id && x.Game == TournamentApi.GameName);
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
    [InlineData("missing-game")]
    [InlineData("unknown-game")]
    public async Task Post_InvalidInputReturns400WithoutPartialCreation(string problem)
    {
        using var api = new TournamentApi();
        using var client = api.AdminClient();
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
            case "missing-game": payload.Remove("gameId"); break;
            case "unknown-game": payload["gameId"] = 999; break;
        }
        using var response = await client.PostAsJsonAsync("/api/tournaments", payload);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotEmpty(details!.Errors);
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
        using var client = api.AdminClient();
        var payload = Payload();
        payload["description"] = new string('x', 100);
        Assert.Equal(100, (await Create(client, payload)).Description!.Length);
    }

    [Fact]
    public async Task Post_MissingInitialStatusReturns409()
    {
        using var api = new TournamentApi(seedStatus: false);
        using var client = api.AdminClient();
        using var response = await client.PostAsJsonAsync("/api/tournaments", Payload());
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_DatabaseFailureRollsBackTournamentGroupsAndParticipants()
    {
        using var api = new TournamentApi();
        using var client = api.AdminClient();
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
