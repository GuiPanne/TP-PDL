using System.Net;
using System.Net.Http.Json;
using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaTournante.Tests;

public sealed class TournamentRegistrationEndpointTests
{
    private static string Route(int tournamentId) => $"/api/tournaments/{tournamentId}/participants";

    /// <summary>Crée un tournoi sans poules de `capacity` joueurs, ouvert aux inscriptions.</summary>
    private static async Task<int> CreateTournament(TournamentApi api, int capacity = 2)
    {
        using var admin = api.AdminClient();
        var created = await TournamentCreationEndpointTests.Create(admin, TournamentCreationEndpointTests.Payload(capacity, groups: false));
        return created.Id;
    }

    private static HttpClient Player(TournamentApi api, string pseudo) => api.ClientFor(api.SeedUser(pseudo));

    private static async Task<string> FirstError(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Values.First()[0];

    private static async Task UpdateTournament(TournamentApi api, int tournamentId, Action<LaTournante.Api.Domain.Entities.Tournament> change)
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tournament = await db.Tournaments.SingleAsync(t => t.Id == tournamentId);
        change(tournament);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Join_RegistersTheConnectedPlayer_WithTheNextSeed()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        var alice = api.SeedUser("Alice");
        using var aliceClient = api.ClientFor(alice);
        using var bobClient = Player(api, "Bob");

        using var first = await aliceClient.PostAsync(Route(tournamentId), null);
        using var second = await bobClient.PostAsync(Route(tournamentId), null);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var registration = (await first.Content.ReadFromJsonAsync<TournamentRegistrationResponse>())!;
        Assert.Equal(new TournamentRegistrationResponse(tournamentId, alice.Id, Seed: 1, RegisteredCount: 1, PlayerCount: 4), registration);
        Assert.Equal(2, (await second.Content.ReadFromJsonAsync<TournamentRegistrationResponse>())!.Seed);

        using var scope = api.Services.CreateScope();
        var participants = await scope.ServiceProvider.GetRequiredService<AppDbContext>().TournamentParticipants
            .Where(p => p.TournamentId == tournamentId).OrderBy(p => p.Seed).ToListAsync();
        Assert.Equal(new int?[] { 1, 2 }, participants.Select(p => p.Seed));
        Assert.Equal(alice.Id, participants[0].UserId);
    }

    [Fact]
    public async Task Join_RequiresAToken()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        using var anonymous = api.Client();

        using var response = await anonymous.PostAsync(Route(tournamentId), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Join_UsesTheTokenAndIgnoresAnyUserIdInTheBody()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        var someoneElse = api.SeedUser("Victime");
        var player = api.SeedUser("Joueur");
        using var client = api.ClientFor(player);

        using var response = await client.PostAsJsonAsync(Route(tournamentId), new { userId = someoneElse.Id });

        Assert.Equal(player.Id, (await response.Content.ReadFromJsonAsync<TournamentRegistrationResponse>())!.UserId);
    }

    [Fact]
    public async Task Join_RejectsASecondRegistrationOfTheSamePlayer()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        using var client = Player(api, "Alice");

        await client.PostAsync(Route(tournamentId), null);
        using var again = await client.PostAsync(Route(tournamentId), null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("Tu es déjà inscrit à ce tournoi.", await FirstError(again));
    }

    [Fact]
    public async Task Join_RejectsPlayersOnceTheTournamentIsFull()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var alice = Player(api, "Alice");
        using var bob = Player(api, "Bob");
        using var charlie = Player(api, "Charlie");

        await alice.PostAsync(Route(tournamentId), null);
        await bob.PostAsync(Route(tournamentId), null);
        using var third = await charlie.PostAsync(Route(tournamentId), null);

        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("Le tournoi est complet.", await FirstError(third));
    }

    [Fact]
    public async Task Join_ReturnsNotFoundForAnUnknownOrPrivateTournament()
    {
        using var api = new TournamentApi();
        var privateId = await CreateTournament(api);
        await UpdateTournament(api, privateId, t => t.IsPublic = false);
        using var client = Player(api, "Alice");

        using var unknown = await client.PostAsync(Route(9999), null);
        using var hidden = await client.PostAsync(Route(privateId), null);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Fact]
    public async Task Join_RejectsATournamentThatIsNoLongerOpen()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        await UpdateTournament(api, tournamentId, t => t.StatusId = 23); // « En cours »
        using var client = Player(api, "Alice");

        using var response = await client.PostAsync(Route(tournamentId), null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Les inscriptions de ce tournoi sont closes.", await FirstError(response));
    }

    [Fact]
    public async Task Join_RejectsAfterTheRegistrationDeadlineOrTheStart()
    {
        using var api = new TournamentApi();
        var closedId = await CreateTournament(api);
        var startedId = await CreateTournament(api);
        await UpdateTournament(api, closedId, t => t.RegistrationClosesAt = DateTime.UtcNow.AddMinutes(-1));
        await UpdateTournament(api, startedId, t => t.StartsAt = DateTime.UtcNow.AddMinutes(-1));
        using var client = Player(api, "Alice");

        using var closed = await client.PostAsync(Route(closedId), null);
        using var started = await client.PostAsync(Route(startedId), null);

        Assert.Equal(HttpStatusCode.Conflict, closed.StatusCode);
        Assert.Equal("La date limite d'inscription est passée.", await FirstError(closed));
        Assert.Equal(HttpStatusCode.Conflict, started.StatusCode);
        Assert.Equal("Le tournoi a déjà commencé.", await FirstError(started));
    }

    [Fact]
    public async Task Join_RejectsATokenWhoseAccountNoLongerExists()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        using var client = api.ClientFor(new LaTournante.Api.Domain.Entities.User { Id = 9999, Pseudo = "Fantome" });

        using var response = await client.PostAsync(Route(tournamentId), null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Join_FillingTheTournamentAllowsTheAdministratorToStartIt()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 2);
        using var admin = api.AdminClient();
        using var alice = Player(api, "Alice");
        using var bob = Player(api, "Bob");

        using var tooEarly = await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);
        await alice.PostAsync(Route(tournamentId), null);
        await bob.PostAsync(Route(tournamentId), null);
        using var started = await admin.PostAsync($"/api/tournaments/{tournamentId}/start", null);

        Assert.Equal(HttpStatusCode.Conflict, tooEarly.StatusCode);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
    }

    // ---------- GET /api/tournaments/{id}/players ----------

    [Fact]
    public async Task Players_ListsRegisteredPlayersBySeed_ForAnonymousVisitors()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api, capacity: 4);
        var zoe = api.SeedUser("Zoe");
        var bob = api.SeedUser("Bob");
        using (var zoeClient = api.ClientFor(zoe)) await zoeClient.PostAsync(Route(tournamentId), null);
        using (var bobClient = api.ClientFor(bob)) await bobClient.PostAsync(Route(tournamentId), null);
        using var anonymous = api.Client();

        var players = await anonymous.GetFromJsonAsync<List<TournamentPlayerResponse>>($"/api/tournaments/{tournamentId}/players");

        Assert.Equal(
            new[] { new TournamentPlayerResponse(zoe.Id, "Zoe", 1, false), new TournamentPlayerResponse(bob.Id, "Bob", 2, false) },
            players);
    }

    [Fact]
    public async Task Players_NeverExposesAccountDetails()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        using (var client = Player(api, "Alice")) await client.PostAsync(Route(tournamentId), null);
        using var anonymous = api.Client();

        var json = await anonymous.GetStringAsync($"/api/tournaments/{tournamentId}/players");

        Assert.DoesNotContain("email", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("admin", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Players_IsEmptyForATournamentWithoutRegistrations()
    {
        using var api = new TournamentApi();
        var tournamentId = await CreateTournament(api);
        using var anonymous = api.Client();

        var players = await anonymous.GetFromJsonAsync<List<TournamentPlayerResponse>>($"/api/tournaments/{tournamentId}/players");

        Assert.Empty(players!);
    }

    [Fact]
    public async Task Players_ReturnsNotFoundForAnUnknownOrPrivateTournament()
    {
        using var api = new TournamentApi();
        var privateId = await CreateTournament(api);
        await UpdateTournament(api, privateId, t => t.IsPublic = false);
        using var anonymous = api.Client();

        using var unknown = await anonymous.GetAsync("/api/tournaments/9999/players");
        using var hidden = await anonymous.GetAsync($"/api/tournaments/{privateId}/players");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }
}
