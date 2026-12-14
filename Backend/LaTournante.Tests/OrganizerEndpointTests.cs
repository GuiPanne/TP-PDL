using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Matches;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

/// <summary>Tâche 0.11 : organisateur d'un tournoi, tournois privés, désinscription et « mes tournois ».</summary>
public sealed class OrganizerEndpointTests
{
    private static string Participants(int tournamentId) => $"/api/tournaments/{tournamentId}/participants";

    private static Dictionary<string, object?> SmallTournament(int capacity = 4, bool isPublic = true)
    {
        var payload = TournamentCreationEndpointTests.Payload(capacity, groups: false);
        payload["isPublic"] = isPublic;
        return payload;
    }

    private static async Task Fill(HttpClient client, int tournamentId, int count, string prefix)
    {
        var pseudos = Enumerable.Range(1, count).Select(i => $"{prefix}_{i}").ToArray();
        using var response = await client.PostAsJsonAsync($"/api/tournaments/{tournamentId}/fictional-players", new { pseudos });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // ---------- Organisateur ----------

    [Fact]
    public async Task Create_RecordsTheConnectedAccountAsOrganizer()
    {
        using var api = new TournamentApi();
        var organizer = api.SeedUser("Organisatrice");
        using var client = api.ClientFor(organizer);

        var created = await TournamentCreationEndpointTests.Create(client, SmallTournament());
        var details = await client.GetFromJsonAsync<TournamentDetailsResponse>($"/api/tournaments/{created.Id}");

        Assert.Equal(organizer.Id, details!.OrganizerId);
        Assert.True(details.IsPublic);
    }

    [Fact]
    public async Task Organizer_RunsTheirOwnTournament_OtherPlayersCannot()
    {
        using var api = new TournamentApi();
        using var organizer = api.ClientFor(api.SeedUser("Organisatrice"));
        using var stranger = api.ClientFor(api.SeedUser("Curieux"));
        var created = await TournamentCreationEndpointTests.Create(organizer, SmallTournament());

        using var strangerFill = await stranger.PostAsJsonAsync(
            $"/api/tournaments/{created.Id}/fictional-players", new { pseudos = new[] { "Intrus" } });
        Assert.Equal(HttpStatusCode.Forbidden, strangerFill.StatusCode);

        await Fill(organizer, created.Id, 4, "Orga");

        using var strangerStart = await stranger.PostAsync($"/api/tournaments/{created.Id}/start", null);
        using var organizerStart = await organizer.PostAsync($"/api/tournaments/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.Forbidden, strangerStart.StatusCode);
        Assert.Equal(HttpStatusCode.OK, organizerStart.StatusCode);

        var run = (await organizer.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{created.Id}/matches"))!;
        var ready = run.Matches.First(m => m.Players.Count == 2 && !m.IsBye);
        var winner = new { winnerUserId = ready.Players[0].UserId };

        using var strangerResult = await stranger.PostAsJsonAsync($"/api/matches/{ready.Id}/result", winner);
        using var organizerResult = await organizer.PostAsJsonAsync($"/api/matches/{ready.Id}/result", winner);
        Assert.Equal(HttpStatusCode.Forbidden, strangerResult.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, organizerResult.StatusCode);
    }

    [Fact]
    public async Task Administrator_CanManageAnyTournament()
    {
        using var api = new TournamentApi();
        using var organizer = api.ClientFor(api.SeedUser("Organisatrice"));
        using var admin = api.AdminClient();
        var created = await TournamentCreationEndpointTests.Create(organizer, SmallTournament());

        await Fill(admin, created.Id, 4, "Admin");
        using var start = await admin.PostAsync($"/api/tournaments/{created.Id}/start", null);

        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
    }

    // ---------- Tournois privés ----------

    [Fact]
    public async Task PrivateTournament_IsVisibleToItsOrganizerAndAdministratorsOnly()
    {
        using var api = new TournamentApi();
        using var organizer = api.ClientFor(api.SeedUser("Organisatrice"));
        using var stranger = api.ClientFor(api.SeedUser("Curieux"));
        using var admin = api.AdminClient();
        using var anonymous = api.Client();
        var created = await TournamentCreationEndpointTests.Create(organizer, SmallTournament(isPublic: false));
        var route = $"/api/tournaments/{created.Id}";

        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{route}/players")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await organizer.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await organizer.GetAsync($"{route}/players")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await organizer.GetAsync($"{route}/matches")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(route)).StatusCode);

        // Un autre compte ne doit pas apprendre que le tournoi existe.
        using var strangerStart = await stranger.PostAsync($"{route}/start", null);
        Assert.Equal(HttpStatusCode.NotFound, strangerStart.StatusCode);

        var list = await anonymous.GetFromJsonAsync<List<TournamentDetailsResponse>>("/api/tournaments");
        Assert.DoesNotContain(list!, t => t.Id == created.Id);

        await Fill(organizer, created.Id, 4, "Prive");
        using var start = await organizer.PostAsync($"{route}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
    }

    // ---------- Mes tournois ----------

    [Fact]
    public async Task Created_ListsTheTournamentsOfTheConnectedAccount_PrivateIncluded()
    {
        using var api = new TournamentApi();
        using var organizer = api.ClientFor(api.SeedUser("Organisatrice"));
        using var other = api.ClientFor(api.SeedUser("Autre"));
        var mine = await TournamentCreationEndpointTests.Create(organizer, SmallTournament());
        var minePrivate = await TournamentCreationEndpointTests.Create(organizer, SmallTournament(isPublic: false));
        await TournamentCreationEndpointTests.Create(other, SmallTournament());

        var created = await organizer.GetFromJsonAsync<List<TournamentDetailsResponse>>("/api/tournaments/created");
        using var anonymous = await api.Client().GetAsync("/api/tournaments/created");

        Assert.Equal(new[] { mine.Id, minePrivate.Id }.Order(), created!.Select(t => t.Id).Order());
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task UserTournaments_AreReservedToTheirOwnerAndAdministrators()
    {
        using var api = new TournamentApi();
        var alice = api.SeedUser("Alice");
        using var aliceClient = api.ClientFor(alice);
        using var bob = api.ClientFor(api.SeedUser("Bob"));
        using var admin = api.AdminClient();
        var created = await TournamentCreationEndpointTests.Create(admin, SmallTournament());
        using var join = await aliceClient.PostAsync(Participants(created.Id), null);
        Assert.Equal(HttpStatusCode.Created, join.StatusCode);
        var route = $"/api/tournaments/user/{alice.Id}";

        using var anonymous = await api.Client().GetAsync(route);
        using var asBob = await bob.GetAsync(route);
        var asAlice = await aliceClient.GetFromJsonAsync<List<UserTournamentResponse>>(route);
        using var asAdmin = await admin.GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asBob.StatusCode);
        var entry = Assert.Single(asAlice!);
        Assert.Equal(created.Id, entry.Id);
        Assert.Equal(1, entry.Seed);
        Assert.Null(entry.FinalRank);
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
    }

    // ---------- Désinscription ----------

    [Fact]
    public async Task Leave_RemovesThePlayerAndRenumbersSeeds()
    {
        using var api = new TournamentApi();
        using var admin = api.AdminClient();
        var created = await TournamentCreationEndpointTests.Create(admin, SmallTournament());
        using var first = api.ClientFor(api.SeedUser("Premier"));
        var second = api.SeedUser("Second");
        using var secondClient = api.ClientFor(second);
        await first.PostAsync(Participants(created.Id), null);
        await secondClient.PostAsync(Participants(created.Id), null);

        using var leave = await first.DeleteAsync(Participants(created.Id));
        using var again = await first.DeleteAsync(Participants(created.Id));
        using var anonymous = await api.Client().DeleteAsync(Participants(created.Id));

        Assert.Equal(HttpStatusCode.NoContent, leave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var players = await admin.GetFromJsonAsync<List<TournamentPlayerResponse>>($"/api/tournaments/{created.Id}/players");
        var remaining = Assert.Single(players!);
        Assert.Equal(second.Id, remaining.UserId);
        Assert.Equal(1, remaining.Seed);
    }

    [Fact]
    public async Task Leave_IsRefusedOnceTheTournamentHasStarted()
    {
        using var api = new TournamentApi();
        using var admin = api.AdminClient();
        var created = await TournamentCreationEndpointTests.Create(admin, SmallTournament());
        using var player = api.ClientFor(api.SeedUser("Joueuse"));
        await player.PostAsync(Participants(created.Id), null);
        await Fill(admin, created.Id, 3, "Remplacant");
        using var start = await admin.PostAsync($"/api/tournaments/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);

        using var leave = await player.DeleteAsync(Participants(created.Id));

        Assert.Equal(HttpStatusCode.Conflict, leave.StatusCode);
    }

    // ---------- Poules ----------

    [Fact]
    public async Task Pools_AreNotQualifiedBeforeTheirMatches_AndTheBracketAvoidsFirstRoundRematches()
    {
        using var api = new TournamentApi();
        using var admin = api.AdminClient();
        var payload = TournamentCreationEndpointTests.Payload(8, groups: true);
        payload["groupCount"] = 2;
        payload["qualifiedPerGroup"] = 2;
        var created = await TournamentCreationEndpointTests.Create(admin, payload);
        await Fill(admin, created.Id, 8, "Poule");
        using var start = await admin.PostAsync($"/api/tournaments/{created.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);

        var run = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{created.Id}/matches"))!;
        Assert.All(run.Groups.SelectMany(g => g.Standings), row => Assert.False(row.Qualified));

        // Le joueur de la place 1 gagne toujours : c'est le scénario qui opposait 1er et 2e d'une même poule.
        foreach (var match in run.Matches.Where(m => m.Stage == "group"))
        {
            using var result = await admin.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { winnerUserId = match.Players[0].UserId });
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        }

        run = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{created.Id}/matches"))!;
        Assert.All(run.Groups, g => Assert.Equal(2, g.Standings.Count(row => row.Qualified)));

        using var bracket = await admin.PostAsync($"/api/tournaments/{created.Id}/bracket", null);
        Assert.Equal(HttpStatusCode.OK, bracket.StatusCode);

        run = (await admin.GetFromJsonAsync<TournamentRunResponse>($"/api/tournaments/{created.Id}/matches"))!;
        var groupOf = run.Groups.SelectMany(g => g.Standings.Select(row => (row.UserId, g.Name))).ToDictionary(x => x.UserId, x => x.Name);
        var firstRound = run.Matches.Where(m => m.Stage == "winners" && m.Round == 1 && m.Players.Count == 2).ToList();

        Assert.Equal(2, firstRound.Count);
        Assert.All(firstRound, m => Assert.NotEqual(groupOf[m.Players[0].UserId], groupOf[m.Players[1].UserId]));
    }
}
