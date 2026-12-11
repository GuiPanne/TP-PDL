using System.Net.Http.Json;
using LaTournante.Api.DTOs.Games;

namespace LaTournante.Tests;

public sealed class GameEndpointTests
{
    [Fact]
    public async Task GetAll_IsPublicAndSortedByName()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        var games = (await client.GetFromJsonAsync<List<GameResponse>>("/api/games"))!;

        Assert.Equal(new[] { "Overwatch 2", TournamentApi.GameName }, games.Select(game => game.Name));
        Assert.Contains(games, game => game.Id == TournamentApi.GameId);
    }
}
