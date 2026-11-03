using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Tests;

public sealed class TournamentProgressionEndpointTests
{
    [Fact]
    public async Task Result_AdvancesWinnerAndLoserIntoTheirTargetSlots()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 6, losers: true);
        var run = await TournamentRunTestClient.Read(client, tournamentId);
        var ready = run.Matches.First(TournamentRunTestClient.IsReady);
        Assert.NotNull(ready.WinnerGoesTo);
        Assert.NotNull(ready.LoserGoesTo);

        await TournamentRunTestClient.Win(client, ready.Id, ready.Players[0].UserId);

        var updated = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.Contains(updated.Matches.Single(match => match.Id == ready.WinnerGoesTo.MatchId).Players,
            player => player.UserId == ready.Players[0].UserId && player.Slot == ready.WinnerGoesTo.Slot);
        Assert.Contains(updated.Matches.Single(match => match.Id == ready.LoserGoesTo.MatchId).Players,
            player => player.UserId == ready.Players[1].UserId && player.Slot == ready.LoserGoesTo.Slot);
    }

    [Fact]
    public async Task GroupResultsUpdateStandingsAndGenerateBracketAutomatically()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 12, groups: true);
        var run = await TournamentRunTestClient.Read(client, tournamentId);

        Assert.All(run.Groups.SelectMany(group => group.Standings), player => Assert.Equal(0, player.Played));
        Assert.All(run.Matches, match =>
        {
            Assert.Equal("group", match.Stage);
            Assert.NotNull(match.GroupName);
            Assert.Null(match.Round);
            Assert.Null(match.Position);
        });

        var firstMatch = run.Matches[0];
        var firstWinner = firstMatch.Players.Min(player => player.UserId);
        await TournamentRunTestClient.Win(client, firstMatch.Id, firstWinner);
        var partial = await TournamentRunTestClient.Read(client, tournamentId);
        var partialGroup = partial.Groups.Single(group => group.Name == firstMatch.GroupName);
        Assert.Contains(partialGroup.Standings, player => player.UserId == firstWinner && player.Played == 1 && player.Wins == 1);
        Assert.All(partialGroup.Standings, player => Assert.False(player.Qualified));

        foreach (var match in run.Matches.Skip(1))
        {
            await TournamentRunTestClient.Win(client, match.Id, match.Players.Min(player => player.UserId));
        }

        run = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.Equal("En cours", run.Status);
        Assert.Contains(run.Matches, match => match.Stage == "winners");
        Assert.All(run.Groups, group =>
        {
            Assert.Equal(2, group.Standings.Count(player => player.Qualified));
            Assert.All(group.Standings, player => Assert.Equal(3, player.Played));
            Assert.Equal(3, group.Standings[0].Wins);
        });

        var finished = await TournamentRunTestClient.PlayToEnd(client, tournamentId);
        Assert.Equal("Terminé", finished.Status);
        Assert.Equal(1, finished.Champion!.UserId);
        Assert.Equal("Joueur 1", finished.Champion.Pseudo);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(6, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(6, true)]
    public async Task CompleteTournamentReturnsChampionAndFinishedStatus(int playerCount, bool losers)
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, playerCount, losers: losers);

        var finished = await TournamentRunTestClient.PlayToEnd(client, tournamentId);

        Assert.Equal("Terminé", finished.Status);
        Assert.Equal(1, finished.Champion!.UserId);
        Assert.All(finished.Matches, match => Assert.NotNull(match.WinnerSlot));
    }
}
