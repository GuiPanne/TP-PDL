using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

public sealed class MatchResultEndpointTests
{
    [Theory]
    [InlineData("wrong-winner")]
    [InlineData("already-played")]
    [InlineData("not-ready")]
    [InlineData("bye")]
    [InlineData("missing-winner")]
    [InlineData("invalid-winner")]
    public async Task InvalidResultReturns400WithoutChangingRun(string problem)
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 6, losers: true);
        var run = await TournamentRunTestClient.Read(client, tournamentId);
        var match = run.Matches.First(TournamentRunTestClient.IsReady);
        object body = new { winnerUserId = match.Players[0].UserId };

        switch (problem)
        {
            case "wrong-winner": body = new { winnerUserId = 999 }; break;
            case "already-played":
                await TournamentRunTestClient.Win(client, match.Id, match.Players[0].UserId);
                break;
            case "not-ready": match = run.Matches.First(game => game.WinnerSlot is null && game.Players.Count < 2); break;
            case "bye": match = run.Matches.First(game => game.WinnerSlot.HasValue && game.Players.Count == 1); break;
            case "missing-winner": body = new { }; break;
            case "invalid-winner": body = new { winnerUserId = 0 }; break;
        }

        var before = await TournamentRunTestClient.Read(client, tournamentId);
        using var response = await client.PostAsJsonAsync($"/api/matches/{match.Id}/result", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(after));
    }

    [Fact]
    public async Task MissingMatchReturns404()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        using var response = await client.PostAsJsonAsync("/api/matches/999999/result", new { winnerUserId = 1 });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task WriteFailureRollsBackResultAndPlayerProgression()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 4);
        var before = await TournamentRunTestClient.Read(client, tournamentId);
        var match = before.Matches.First(TournamentRunTestClient.IsReady);

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_advance BEFORE INSERT ON jouer BEGIN SELECT RAISE(ABORT, 'test failure'); END;");
        }

        using var response = await client.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { winnerUserId = match.Players[0].UserId });
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var after = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(after));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GrandFinalRequiresResetOnlyIfLoserBracketChampionWins(bool resetRequired)
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 4, losers: true);
        int grandFinalId;
        int resetId;

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var route = await db.Set<WinnerRoute>().Include(route => route.Target).SingleAsync(route => route.Target.IsConditional);
            grandFinalId = route.SourceMatchId;
            resetId = route.TargetMatchId;
        }

        var run = await TournamentRunTestClient.Read(client, tournamentId);
        for (var action = 0; action < 20 && run.Matches.Single(match => match.Id == grandFinalId).Players.Count < 2; action++)
        {
            var ready = run.Matches.First(match => match.Id != grandFinalId && TournamentRunTestClient.IsReady(match));
            await TournamentRunTestClient.Win(client, ready.Id, ready.Players.Min(player => player.UserId));
            run = await TournamentRunTestClient.Read(client, tournamentId);
        }

        var grandFinal = run.Matches.Single(match => match.Id == grandFinalId);
        var winner = grandFinal.Players.Single(player => player.Slot == (resetRequired ? 2 : 1));
        await TournamentRunTestClient.Win(client, grandFinalId, winner.UserId);
        run = await TournamentRunTestClient.Read(client, tournamentId);

        if (resetRequired)
        {
            Assert.False(run.IsFinished);
            var reset = run.Matches.Single(match => match.Id == resetId);
            Assert.Equal(2, reset.Players.Count);
            winner = reset.Players[1];
            await TournamentRunTestClient.Win(client, resetId, winner.UserId);
            run = await TournamentRunTestClient.Read(client, tournamentId);
        }
        else
        {
            Assert.DoesNotContain(run.Matches, match => match.Id == resetId);
        }

        Assert.True(run.IsFinished);
        Assert.Equal(winner.UserId, run.Champion!.UserId);
        Assert.All(run.Matches, match => Assert.NotNull(match.WinnerSlot));
    }
}
