using System.Net;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

public sealed class TournamentRunEndpointTests
{
    [Fact]
    public async Task Get_DoesNotExposePrivateTournament()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var payload = TournamentCreationEndpointTests.Payload();
        payload["isPublic"] = false;
        var tournament = await TournamentCreationEndpointTests.Create(client, payload);

        using var response = await client.GetAsync($"/api/tournaments/{tournament.Id}/matches");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_BeforeStartReturnsConfigurationWithoutMatches_And404ForUnknownTournament()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournament = await TournamentCreationEndpointTests.Create(client, TournamentCreationEndpointTests.Payload());
        var run = await TournamentRunTestClient.Read(client, tournament.Id);

        Assert.Equal("Inscriptions ouvertes", run.Status);
        Assert.False(run.IsFinished);
        Assert.Null(run.Champion);
        Assert.Empty(run.Matches);
        Assert.Equal(new[] { "Poule A", "Poule B", "Poule C" }, run.Groups.Select(group => group.Name));

        using var missing = await client.GetAsync("/api/tournaments/999999/matches");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Get_ReturnsStagesPlayersPositionsAndBothProgressionRoutes()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 6, losers: true);
        var run = await TournamentRunTestClient.Read(client, tournamentId);

        Assert.Equal("En cours", run.Status);
        Assert.Empty(run.Groups);
        Assert.Equal(13, run.Matches.Count);
        Assert.Contains(run.Matches, match => match.Stage == "losers");
        Assert.Contains(run.Matches, match => match.Stage == "winners");
        Assert.All(run.Matches, match =>
        {
            Assert.True(match.Round >= 1);
            Assert.True(match.Position >= 1);
            Assert.Null(match.GroupName);
            Assert.All(match.Players, player => Assert.Equal($"Joueur {player.UserId}", player.Pseudo));
        });

        var byes = run.Matches.Where(match => match.WinnerSlot.HasValue && match.Players.Count == 1).ToArray();
        Assert.Equal(2, byes.Length);
        foreach (var bye in byes)
        {
            Assert.Null(bye.PlayedAt);
            Assert.Null(bye.Players[0].Score);
            Assert.Null(bye.LoserGoesTo);
            Assert.NotNull(bye.WinnerGoesTo);
            var target = run.Matches.Single(match => match.Id == bye.WinnerGoesTo.MatchId);
            Assert.Contains(target.Players, player => player.UserId == bye.Players[0].UserId && player.Slot == bye.WinnerGoesTo.Slot);
        }

    }

    [Fact]
    public async Task Get_ReadsPartialAndCompletedGroupStandings()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 12, groups: true);
        var initial = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.All(initial.Groups.SelectMany(group => group.Standings), player => Assert.Equal(0, player.Played));
        Assert.All(initial.Matches, match =>
        {
            Assert.Equal("group", match.Stage);
            Assert.NotNull(match.GroupName);
            Assert.Null(match.Round);
            Assert.Null(match.Position);
        });

        var firstMatch = initial.Matches[0];
        var firstWinner = firstMatch.Players.Min(player => player.UserId);
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var match = await db.Set<TournamentMatch>().Include(match => match.Players).SingleAsync(match => match.Id == firstMatch.Id);
            match.PlayerOneWon = match.Players.Single(player => player.Slot == 1).UserId == firstWinner;
            match.PlayerTwoWon = !match.PlayerOneWon;
            await db.SaveChangesAsync();
        }

        var partial = await TournamentRunTestClient.Read(client, tournamentId);
        var partialGroup = partial.Groups.Single(group => group.Name == firstMatch.GroupName);
        Assert.Contains(partialGroup.Standings, player => player.UserId == firstWinner && player.Played == 1 && player.Wins == 1);
        Assert.All(partialGroup.Standings, player => Assert.False(player.Qualified));

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var matches = await db.Set<TournamentMatch>().Include(match => match.Players).ToListAsync();
            foreach (var match in matches)
            {
                var winner = match.Players.Min(player => player.UserId);
                match.PlayerOneWon = match.Players.Single(player => player.Slot == 1).UserId == winner;
                match.PlayerTwoWon = !match.PlayerOneWon;
            }
            await db.SaveChangesAsync();
        }

        var completed = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.All(completed.Groups, group =>
        {
            Assert.Equal(2, group.Standings.Count(player => player.Qualified));
            Assert.All(group.Standings, player => Assert.Equal(3, player.Played));
            Assert.Equal(3, group.Standings[0].Wins);
        });
    }

    [Fact]
    public async Task Get_ReadsStoredChampionOfFinishedTournament()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var tournamentId = await TournamentRunTestClient.Start(client, 4);
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tournament = await db.Tournaments.Include(tournament => tournament.Participants).SingleAsync(tournament => tournament.Id == tournamentId);
            tournament.Status = await db.TournamentStatuses.SingleOrDefaultAsync(status => status.Label == "Terminé")
                ?? new TournamentStatus { Label = "Terminé" };
            tournament.IsFinished = true;
            tournament.Participants.Single(player => player.UserId == 1).FinalRank = 1;
            await db.SaveChangesAsync();
        }

        var run = await TournamentRunTestClient.Read(client, tournamentId);
        Assert.True(run.IsFinished);
        Assert.Equal("Terminé", run.Status);
        Assert.Equal(1, run.Champion!.UserId);
        Assert.Equal("Joueur 1", run.Champion.Pseudo);
    }
}
