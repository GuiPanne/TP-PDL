using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Matches;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

/// <summary>Joueurs fictifs et déroulé complet d'un tournoi (démonstration administrateur).</summary>
public sealed class DemoTournamentEndpointTests
{
    private static string Fictional(int tournamentId) => $"/api/tournaments/{tournamentId}/fictional-players";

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

    private static string[] Pseudos(int count, string prefix = "Fictif") =>
        Enumerable.Range(1, count).Select(i => $"{prefix}_{i}").ToArray();

    private static async Task<List<TournamentPlayerResponse>> Fill(HttpClient admin, int tournamentId, params string[] pseudos)
    {
        using var response = await admin.PostAsJsonAsync(Fictional(tournamentId), new { pseudos });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<TournamentPlayerResponse>>())!;
    }

    private static async Task<ValidationProblemDetails> Problem(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!;

    // ---------- Joueurs fictifs ----------

    [Fact]
    public async Task AddFictionalPlayers_RegistersGuestAccountsAfterRealPlayers()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        using (var player = api.ClientFor(api.SeedUser("VraiJoueur")))
        {
            await player.PostAsync($"/api/tournaments/{tournamentId}/participants", null);
        }
        using var admin = api.AdminClient();

        var players = await Fill(admin, tournamentId, "Kaori", "Zeph", "NovaStrike");

        Assert.Equal(new[] { "VraiJoueur", "Kaori", "Zeph", "NovaStrike" }, players.Select(p => p.Pseudo));
        Assert.Equal(new int?[] { 1, 2, 3, 4 }, players.Select(p => p.Seed));
        Assert.Equal(new[] { false, true, true, true }, players.Select(p => p.IsFictional));

        using var scope = api.Services.CreateScope();
        var kaori = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.SingleAsync(u => u.Pseudo == "Kaori");
        Assert.True(kaori.IsGuest);
        Assert.False(kaori.IsAdmin);
        Assert.Null(kaori.Email);
        Assert.Null(kaori.PasswordHash);
    }

    [Fact]
    public async Task FictionalPlayers_CannotLogIn()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, "Kaori");
        using var anonymous = api.Client();

        using var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { pseudo = "Kaori", password = "nimportequoi" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddFictionalPlayers_IsReservedToTheOrganizerAndAdministrators()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var anonymous = api.Client();
        using var player = api.UserClient();

        using var withoutToken = await anonymous.PostAsJsonAsync(Fictional(tournamentId), new { pseudos = new[] { "Kaori" } });
        using var asPlayer = await player.PostAsJsonAsync(Fictional(tournamentId), new { pseudos = new[] { "Kaori" } });

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asPlayer.StatusCode);
    }

    [Fact]
    public async Task AddFictionalPlayers_PointsAtEachInvalidPseudo()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        using var admin = api.AdminClient();

        using var response = await admin.PostAsJsonAsync(Fictional(tournamentId), new { pseudos = new[] { "Kaori", "a", "kaori", "pas valide !" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(new[] { "Pseudos[1]", "Pseudos[2]", "Pseudos[3]" }, (await Problem(response)).Errors.Keys.Order());
    }

    [Fact]
    public async Task AddFictionalPlayers_RejectsPseudosAlreadyTakenByAnyAccount()
    {
        using var api = new TournamentApi();
        var first = await CreateTournament(api, capacity: 2);
        var second = await CreateTournament(api, capacity: 2);
        api.SeedUser("VraiCompte");
        using var admin = api.AdminClient();
        await Fill(admin, first, "Kaori");

        using var response = await admin.PostAsJsonAsync(Fictional(second), new { pseudos = new[] { "KAORI", "vraicompte" } });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await Problem(response);
        Assert.Equal(new[] { "Pseudos[0]", "Pseudos[1]" }, problem.Errors.Keys.Order());
        Assert.Equal("« KAORI » est déjà pris.", problem.Errors["Pseudos[0]"][0]);
    }

    [Fact]
    public async Task AddFictionalPlayers_RejectsMorePlayersThanFreePlaces()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, "Kaori");

        using var tooMany = await admin.PostAsJsonAsync(Fictional(tournamentId), new { pseudos = new[] { "Zeph", "Lumen" } });
        using var empty = await admin.PostAsJsonAsync(Fictional(tournamentId), new { pseudos = Array.Empty<string>() });

        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        Assert.Equal("Il ne reste que 1 place.", (await Problem(tooMany)).Errors.Values.First()[0]);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task RemoveFictionalPlayer_RenumbersSeedsAndDeletesTheAccount()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        using var admin = api.AdminClient();
        var players = await Fill(admin, tournamentId, "Kaori", "Zeph", "Lumen");

        using var response = await admin.DeleteAsync($"{Fictional(tournamentId)}/{players[0].UserId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var remaining = await admin.GetFromJsonAsync<List<TournamentPlayerResponse>>($"/api/tournaments/{tournamentId}/players");
        Assert.Equal(new[] { ("Zeph", (int?)1), ("Lumen", (int?)2) }, remaining!.Select(p => (p.Pseudo, p.Seed)));

        using var scope = api.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.AnyAsync(u => u.Pseudo == "Kaori"));
    }

    [Fact]
    public async Task RemoveFictionalPlayer_RefusesRealPlayersAndStartedTournaments()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        var real = api.SeedUser("VraiJoueur");
        using (var player = api.ClientFor(real))
        {
            await player.PostAsync($"/api/tournaments/{tournamentId}/participants", null);
        }
        using var admin = api.AdminClient();
        var players = await Fill(admin, tournamentId, "Kaori");

        using var realPlayer = await admin.DeleteAsync($"{Fictional(tournamentId)}/{real.Id}");
        await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        using var afterStart = await admin.DeleteAsync($"{Fictional(tournamentId)}/{players[1].UserId}");

        Assert.Equal(HttpStatusCode.Conflict, realPlayer.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, afterStart.StatusCode);
    }

    // ---------- Déroulé ----------

    [Fact]
    public async Task Matches_AreEmptyBeforeTheStart_AndHiddenForUnknownTournaments()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var anonymous = api.Client();

        var run = await anonymous.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches");
        using var unknown = await anonymous.GetAsync("/api/tournaments/9999/matches");

        Assert.Equal("Inscriptions ouvertes", run!.Status);
        Assert.Empty(run.Matches);
        Assert.Empty(run.Groups);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task Result_IsValidatedAndReservedToTheOrganizerAndAdministrators()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, Pseudos(4));
        await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        var run = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!;
        var ready = run.Matches.First(m => m.Players.Count == 2);
        var waiting = run.Matches.First(m => m.Players.Count < 2);
        var winner = ready.Players[0].UserId;
        using var player = api.UserClient();
        string Result(int matchId) => $"/api/matches/{matchId}/result";

        using var asPlayer = await player.PostAsJsonAsync(Result(ready.Id), new { winnerUserId = winner });
        using var stranger = await admin.PostAsJsonAsync(Result(ready.Id), new { winnerUserId = waiting.Id + 999 });
        using var notReady = await admin.PostAsJsonAsync(Result(waiting.Id), new { winnerUserId = winner });
        using var unknown = await admin.PostAsJsonAsync(Result(99999), new { winnerUserId = winner });
        using var first = await admin.PostAsJsonAsync(Result(ready.Id), new { winnerUserId = winner });
        using var twice = await admin.PostAsJsonAsync(Result(ready.Id), new { winnerUserId = winner });

        Assert.Equal(HttpStatusCode.Forbidden, asPlayer.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, stranger.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, notReady.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
    }

    [Fact]
    public async Task Result_MovesTheWinnerAndTheLoserToTheirNextMatches()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4, losers: true);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, Pseudos(4));
        await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        var before = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!;
        var match = before.Matches.First(m => m.Stage == "winners" && m.Players.Count == 2);
        var winner = match.Players.Single(p => p.Slot == 2);
        var loser = match.Players.Single(p => p.Slot == 1);

        await admin.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { winnerUserId = winner.UserId });

        var after = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!;
        Assert.Equal(2, after.Matches.Single(m => m.Id == match.Id).WinnerSlot);
        var winnerTarget = after.Matches.Single(m => m.Id == match.WinnerGoesTo!.MatchId);
        var loserTarget = after.Matches.Single(m => m.Id == match.LoserGoesTo!.MatchId);
        Assert.Contains(winnerTarget.Players, p => p.UserId == winner.UserId && p.Slot == match.WinnerGoesTo.Slot);
        Assert.Contains(loserTarget.Players, p => p.UserId == loser.UserId && p.Slot == match.LoserGoesTo.Slot);
        Assert.Equal("losers", loserTarget.Stage);
        Assert.True(winner.IsFictional);
    }

    public static TheoryData<int, bool, int?, int?, bool> Formats() => new()
    {
        // capacité, loser bracket, poules, qualifiés par poule, le joueur en place 2 gagne toujours
        { 2, false, null, null, false },
        { 6, false, null, null, false },   // 2 byes
        { 8, true, null, null, false },    // le champion du tableau gagnant gagne la première finale
        { 8, true, null, null, true },     // le champion du loser bracket gagne : finale décisive jouée
        { 5, true, null, null, true },     // byes et loser bracket
        { 12, true, 3, 2, false },         // poules puis double élimination (6 qualifiés, 2 byes)
        { 16, false, 4, 2, true },         // poules puis élimination directe
    };

    [Theory]
    [MemberData(nameof(Formats))]
    public async Task FullDemo_FromFictionalPlayersToTheChampion(
        int capacity,
        bool losers,
        int? groupCount,
        int? qualifiedPerGroup,
        bool secondSlotWins)
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity, losers, groupCount, qualifiedPerGroup);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, Pseudos(capacity));
        using var start = await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);

        var played = 0;
        var sawDecisiveFinal = false;
        TournamentRunResponse run;
        while (true)
        {
            run = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!;
            if (run.IsFinished)
            {
                break;
            }

            var ready = run.Matches.FirstOrDefault(m => m.WinnerSlot is null && m.Players.Count == 2);
            if (ready is null)
            {
                // Toutes les poules sont jouées : l'administrateur génère le tableau.
                Assert.NotEmpty(run.Groups);
                Assert.DoesNotContain(run.Matches, m => m.Stage != "group");
                using var bracket = await admin.PostAsync($"/api/tournaments/{tournamentId}/bracket", null);
                Assert.Equal(HttpStatusCode.OK, bracket.StatusCode);
                continue;
            }

            sawDecisiveFinal |= ready.IsConditional;
            var winner = ready.Players.Single(p => p.Slot == (secondSlotWins ? 2 : 1));
            using var result = await admin.PostAsJsonAsync($"/api/matches/{ready.Id}/result", new { winnerUserId = winner.UserId });
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            Assert.True(++played < 200, "Le tournoi ne se termine pas.");
        }

        Assert.Equal("Terminé", run.Status);
        Assert.NotNull(run.Champion);
        Assert.True(run.Champion!.IsFictional);
        Assert.DoesNotContain(run.Matches, m => m.WinnerSlot is null && m.Players.Count == 2);
        Assert.Equal(losers && secondSlotWins, sawDecisiveFinal);

        var tournament = await admin.GetFromJsonAsync<TournamentDetailsResponse>($"/api/tournaments/{tournamentId}");
        Assert.True(tournament!.IsFinished);

        using var scope = api.Services.CreateScope();
        var ranks = await scope.ServiceProvider.GetRequiredService<AppDbContext>().TournamentParticipants
            .Where(p => p.TournamentId == tournamentId && p.FinalRank != null)
            .ToDictionaryAsync(p => p.UserId, p => p.FinalRank);
        Assert.Equal(1, ranks[run.Champion.UserId]);
        Assert.Contains(2, ranks.Values);
    }

    [Fact]
    public async Task Result_IsRefusedOnceTheTournamentIsFinished()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, Pseudos(2));
        await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        var final = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{tournamentId}/matches"))!.Matches.Single();
        await admin.PostAsJsonAsync($"/api/matches/{final.Id}/result", new { winnerUserId = final.Players[0].UserId });

        using var again = await admin.PostAsJsonAsync($"/api/matches/{final.Id}/result", new { winnerUserId = final.Players[1].UserId });

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("Le tournoi n'est pas en cours.", (await Problem(again)).Errors.Values.First()[0]);
    }

    // ---------- Suggestions de pseudos et lancement ----------

    [Fact]
    public async Task Suggestions_NeverProposeAPseudoAlreadyUsedOnTheSite()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 8);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, "Kaori", "Zeph", "NovaStrike");
        api.SeedUser("Lumen");

        var suggestions = await admin.GetFromJsonAsync<List<string>>("/api/tournaments/fictional-players/suggestions?count=60");

        Assert.Equal(60, suggestions!.Count);
        Assert.Equal(60, suggestions.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.DoesNotContain(suggestions, name => new[] { "kaori", "zeph", "novastrike", "lumen" }.Contains(name.ToLower()));
        // La liste de noms est épuisée : la suite est numérotée.
        Assert.Contains("Joueur_1", suggestions);
    }

    [Fact]
    public async Task Suggestions_RequireAConnectedAccount()
    {
        using var api = new TournamentApi();
        using var anonymous = api.Client();
        using var player = api.UserClient();

        using var withoutToken = await anonymous.GetAsync("/api/tournaments/fictional-players/suggestions?count=3");
        using var asPlayer = await player.GetAsync("/api/tournaments/fictional-players/suggestions?count=3");

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asPlayer.StatusCode);
    }

    [Fact]
    public async Task SuggestedPseudos_CanAllBeAdded()
    {
        using var api = new TournamentApi();
        var first = await CreateTournament(api, capacity: 8);
        var second = await CreateTournament(api, capacity: 8);
        using var admin = api.AdminClient();
        await Fill(admin, first, (await admin.GetFromJsonAsync<string[]>("/api/tournaments/fictional-players/suggestions?count=8"))!);

        var players = await Fill(admin, second, (await admin.GetFromJsonAsync<string[]>("/api/tournaments/fictional-players/suggestions?count=8"))!);

        Assert.Equal(8, players.Count);
    }

    [Fact]
    public async Task Start_ExplainsThatTheTournamentMustBeFull()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, "Kaori");

        using var response = await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Le tournoi doit être complet pour être lancé (1 / 4 inscrits).", (await Problem(response)).Errors.Values.First()[0]);
    }

    [Fact]
    public async Task TournamentDetails_CountRegisteredPlayers()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        using var admin = api.AdminClient();
        await Fill(admin, tournamentId, "Kaori", "Zeph");

        var details = await admin.GetFromJsonAsync<TournamentDetailsResponse>($"/api/tournaments/{tournamentId}");
        var all = await admin.GetFromJsonAsync<List<TournamentDetailsResponse>>("/api/tournaments");

        Assert.Equal(2, details!.RegisteredCount);
        Assert.Equal(2, all!.Single(t => t.Id == tournamentId).RegisteredCount);
    }
}
