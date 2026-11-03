using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

public sealed class TournamentGenerationEndpointTests
{
    [Fact]
    public async Task Start_SixPlayersPersistsResolvedByesAndAdvancesSeedsOneAndTwo()
    {
        using var api = new TournamentApi();
        using var client = api.AdminClient();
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
        using var client = api.AdminClient();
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
        using var client = api.AdminClient();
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
        await RecordPoolResults(api);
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

    private static async Task RecordPoolResults(TournamentApi api)
    {
        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var groups = await dbContext.Set<TournamentGroup>()
            .OrderBy(group => group.Id)
            .Include(group => group.Matches)
            .ThenInclude(match => match.Players)
            .ToListAsync();

        // Ces joueurs ont des seeds initiaux moins bons, mais gagnent leur poule.
        var champions = new[] { 6, 5, 4 };
        var winningScores = new[] { 1, 4, 3 };

        for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            foreach (var match in groups[groupIndex].Matches)
            {
                var players = match.Players.OrderBy(player => player.Slot).ToArray();
                var champion = champions[groupIndex];
                var winnerId = players.Any(player => player.UserId == champion)
                    ? champion
                    : players.Min(player => player.UserId);

                match.PlayerOneWon = players[0].UserId == winnerId;
                match.PlayerTwoWon = players[1].UserId == winnerId;
                var winnerScore = winnerId == champion ? winningScores[groupIndex] : 1;

                foreach (var player in players)
                {
                    player.Score = player.UserId == winnerId ? winnerScore : 0;
                }
            }
        }

        await dbContext.SaveChangesAsync();
    }
}
