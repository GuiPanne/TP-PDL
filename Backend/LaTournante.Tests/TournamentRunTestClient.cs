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

}
