using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Tests;

internal static class TournamentRunTestClient
{
    internal static async Task<int> Start(HttpClient client, int playerCount, bool groups = false, bool losers = false)
    {
        var payload = TournamentCreationEndpointTests.Payload(
            playerCount, groups, losers, Enumerable.Range(1, playerCount).ToArray());
        var tournament = await TournamentCreationEndpointTests.Create(client, payload);

        using var response = await client.PostAsync($"/api/tournaments/{tournament.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return tournament.Id;
    }

    internal static async Task<TournamentRunResponse> Read(HttpClient client, int tournamentId)
    {
        return (await client.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!;
    }

    internal static async Task Win(HttpClient client, int matchId, int userId)
    {
        using var response = await client.PostAsJsonAsync($"/api/matches/{matchId}/result", new { winnerUserId = userId });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    internal static bool IsReady(TournamentRunMatchResponse match)
    {
        return match.WinnerSlot is null && match.Players.Count == 2;
    }

    internal static async Task<TournamentRunResponse> PlayToEnd(HttpClient client, int tournamentId)
    {
        var run = await Read(client, tournamentId);

        for (var action = 0; action < 200 && !run.IsFinished; action++)
        {
            var ready = run.Matches.FirstOrDefault(IsReady);
            Assert.NotNull(ready);
            await Win(client, ready.Id, ready.Players.Min(player => player.UserId));
            run = await Read(client, tournamentId);
        }

        Assert.True(run.IsFinished);
        return run;
    }
}
