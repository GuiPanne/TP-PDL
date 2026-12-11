using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Matches;
using LaTournante.Api.DTOs.Users;
using LaTournante.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

public sealed class TournamentRankingTests
{
    [Fact]
    public void Compute_GivesTiedPlacesToPlayersEliminatedAtTheSameStage()
    {
        // 8 joueurs en élimination directe : quarts (profondeur 0), demis (1), finale (2).
        int[] players = [1, 2, 3, 4, 5, 6, 7, 8];
        EliminationMatch[] eliminations =
        [
            new(2, 0), new(4, 0), new(6, 0), new(8, 0), // quarts
            new(3, 1), new(7, 1) // demis
        ];

        var ranks = TournamentRanking.Compute(players, championId: 1, runnerUpId: 5, eliminations);

        Assert.Equal(1, ranks[1]);
        Assert.Equal(2, ranks[5]);
        Assert.Equal(3, ranks[3]);
        Assert.Equal(3, ranks[7]);
        Assert.All(new[] { 2, 4, 6, 8 }, id => Assert.Equal(5, ranks[id]));
    }

    [Fact]
    public void Compute_PutsPlayersWhoNeverReachedTheBracketLast()
    {
        int[] players = [1, 2, 3, 4, 5];
        EliminationMatch[] eliminations = [new(3, 0)];

        var ranks = TournamentRanking.Compute(players, championId: 1, runnerUpId: 2, eliminations);

        Assert.Equal(3, ranks[3]);
        Assert.Equal(4, ranks[4]);
        Assert.Equal(4, ranks[5]);
    }

    [Fact]
    public void Depths_ChainsMatchesThroughWinnerAndLoserRoutes()
    {
        // 1 et 2 alimentent 3 (gagnants) ; 1 et 2 alimentent aussi 4 (perdants) ; 3 et 4 alimentent 5.
        var depths = TournamentRanking.Depths(
            [1, 2, 3, 4, 5],
            [(1, 3), (2, 3), (1, 4), (2, 4), (3, 5), (4, 5)]);

        Assert.Equal(0, depths[1]);
        Assert.Equal(1, depths[3]);
        Assert.Equal(1, depths[4]);
        Assert.Equal(2, depths[5]);
    }
}

public sealed class PlayerProfileTests
{
    private static string Profile(int userId) => $"/api/users/{userId}/profile";

    private static async Task<int> CreateTournament(
        TournamentApi api,
        int capacity,
        bool losers = false,
        int? groupCount = null,
        int? qualifiedPerGroup = null)
    {
        var payload = TournamentCreationEndpointTests.Payload(capacity, groups: groupCount is not null, losers: losers);
        payload["groupCount"] = groupCount;
        payload["qualifiedPerGroup"] = qualifiedPerGroup;
        using var admin = api.AdminClient();
        return (await TournamentCreationEndpointTests.Create(admin, payload)).Id;
    }

    /// <summary>Remplit le tournoi de joueurs fictifs, le lance et joue tous les matchs (le joueur de la place 1 gagne).</summary>
    private static async Task PlayOut(TournamentApi api, int tournamentId, int capacity)
    {
        using var admin = api.AdminClient();
        var pseudos = Enumerable.Range(1, capacity).Select(i => $"Fictif_{tournamentId}_{i}").ToArray();
        using var fill = await admin.PostAsJsonAsync($"/api/tournaments/{tournamentId}/fictional-players", new { pseudos });
        Assert.Equal(HttpStatusCode.Created, fill.StatusCode);
        using var start = await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);

        for (var i = 0; i < 300; i++)
        {
            var run = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!;
            if (run.IsFinished)
            {
                return;
            }

            var ready = run.Matches.FirstOrDefault(m => m.WinnerSlot is null && m.Players.Count == 2);
            if (ready is null)
            {
                using var bracket = await admin.PostAsync($"/api/tournaments/{tournamentId}/bracket", null);
                Assert.Equal(HttpStatusCode.OK, bracket.StatusCode);
                continue;
            }

            var winner = ready.Players.OrderBy(p => p.Slot).First();
            using var result = await admin.PostAsJsonAsync($"/api/matches/{ready.Id}/result", new { winnerUserId = winner.UserId });
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        }

        Assert.Fail("Le tournoi ne se termine pas.");
    }

    private static async Task<Dictionary<int, int?>> Ranks(TournamentApi api, int tournamentId)
    {
        using var scope = api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().TournamentParticipants
            .Where(p => p.TournamentId == tournamentId)
            .ToDictionaryAsync(p => p.UserId, p => p.FinalRank);
    }

    private static async Task<int> SeedTournament(
        TournamentApi api,
        string name,
        int statusId,
        bool isPublic,
        int userId,
        int? finalRank = null,
        bool isFinished = false)
    {
        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tournament = new Tournament
        {
            Name = name,
            StatusId = statusId,
            StartsAt = DateTime.UtcNow.AddDays(statusId == 17 ? 5 : -5),
            IsPublic = isPublic,
            IsFinished = isFinished,
            PlayerCount = 8
        };
        dbContext.Tournaments.Add(tournament);
        dbContext.TournamentParticipants.Add(new TournamentParticipant { Tournament = tournament, UserId = userId, Seed = 3, FinalRank = finalRank });
        await dbContext.SaveChangesAsync();
        return tournament.Id;
    }

    // ---------- Classement final ----------

    [Fact]
    public async Task Finish_RanksEveryPlayer_SemiFinalistsShareThirdPlace()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        await PlayOut(api, tournamentId, 4);

        var ranks = await Ranks(api, tournamentId);

        Assert.Equal(new int?[] { 1, 2, 3, 3 }, ranks.Values.OrderBy(rank => rank));
    }

    [Fact]
    public async Task Finish_RanksEveryPlayer_WithAnEightPlayerBracket()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 8);
        await PlayOut(api, tournamentId, 8);

        var ranks = await Ranks(api, tournamentId);

        Assert.Equal(new int?[] { 1, 2, 3, 3, 5, 5, 5, 5 }, ranks.Values.OrderBy(rank => rank));
    }

    [Fact]
    public async Task Finish_RanksEveryPlayer_WithADoubleEliminationBracket()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 8, losers: true);
        await PlayOut(api, tournamentId, 8);

        var ranks = await Ranks(api, tournamentId);

        Assert.All(ranks.Values, rank => Assert.NotNull(rank));
        Assert.Equal(1, ranks.Values.Count(rank => rank == 1));
        Assert.Equal(1, ranks.Values.Count(rank => rank == 2));
        Assert.Equal(1, ranks.Values.Count(rank => rank == 3));
        Assert.DoesNotContain(ranks.Values, rank => rank < 1);
    }

    [Fact]
    public async Task Finish_PlayersWhoDidNotQualifyFromTheGroupsShareTheLastPlace()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 8, groupCount: 2, qualifiedPerGroup: 2);
        await PlayOut(api, tournamentId, 8);

        var ranks = await Ranks(api, tournamentId);

        // 4 qualifiés : 1er, 2e et deux demi-finalistes 3es ; les 4 éliminés en poule sont 5es.
        Assert.Equal(new int?[] { 1, 2, 3, 3, 5, 5, 5, 5 }, ranks.Values.OrderBy(rank => rank));
    }

    // ---------- Profil d'un joueur ----------

    [Fact]
    public async Task Profile_RequiresAToken()
    {
        using var api = new TournamentApi();
        using var anonymous = api.Client();

        using var response = await anonymous.GetAsync(Profile(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_ReturnsNotFoundForAnUnknownPlayer()
    {
        using var api = new TournamentApi();
        using var client = api.UserClient();

        using var response = await client.GetAsync(Profile(987654));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Profile_ShowsOtherPlayersOnlyTheirFinishedPublicTournaments()
    {
        using var api = new TournamentApi();
        var target = api.SeedUser("Cible");
        var finished = await SeedTournament(api, "Terminé public", statusId: 31, isPublic: true, target.Id, finalRank: 2, isFinished: true);
        await SeedTournament(api, "Terminé privé", statusId: 31, isPublic: false, target.Id, finalRank: 1, isFinished: true);
        await SeedTournament(api, "À venir", statusId: 17, isPublic: true, target.Id);
        await SeedTournament(api, "En cours", statusId: 23, isPublic: true, target.Id);
        using var viewer = api.UserClient();

        using var response = await viewer.GetAsync(Profile(target.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = (await response.Content.ReadFromJsonAsync<PlayerProfileResponse>())!;
        Assert.Equal("Cible", profile.Pseudo);
        Assert.False(profile.IsFictional);
        var entry = Assert.Single(profile.History);
        Assert.Equal(finished, entry.TournamentId);
        Assert.Equal(2, entry.FinalRank);
        Assert.Equal(3, entry.Seed);
        Assert.Equal("finished", entry.State);
        // Ni l'email ni le hash du mot de passe ne sont exposés.
        var json = await (await viewer.GetAsync(Profile(target.Id))).Content.ReadAsStringAsync();
        Assert.DoesNotContain("@", json);
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Profile_ShowsThePlayerHimselfAllHisTournaments()
    {
        using var api = new TournamentApi();
        var me = api.SeedUser("Moi");
        await SeedTournament(api, "Terminé", statusId: 31, isPublic: true, me.Id, finalRank: 4, isFinished: true);
        await SeedTournament(api, "Privé", statusId: 31, isPublic: false, me.Id, finalRank: 1, isFinished: true);
        await SeedTournament(api, "À venir", statusId: 17, isPublic: true, me.Id);
        await SeedTournament(api, "En cours", statusId: 23, isPublic: true, me.Id);
        using var client = api.ClientFor(me);

        var profile = (await client.GetFromJsonAsync<PlayerProfileResponse>(Profile(me.Id)))!;

        Assert.Equal(4, profile.History.Count);
        Assert.Equal(new[] { "finished", "finished", "ongoing", "upcoming" }, profile.History.Select(e => e.State).Order());
        Assert.Equal("upcoming", profile.History[0].State); // le plus récent (date de début future) en premier
    }

    [Fact]
    public async Task Profile_MarksFictionalPlayers()
    {
        using var api = new TournamentApi();
        var guest = api.SeedUser("Invité", isGuest: true);
        using var client = api.UserClient();

        var profile = (await client.GetFromJsonAsync<PlayerProfileResponse>(Profile(guest.Id)))!;

        Assert.True(profile.IsFictional);
        Assert.Empty(profile.History);
    }
}
