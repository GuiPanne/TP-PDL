using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Auth;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace LaTournante.Tests;

public sealed class AuthEndpointTests
{
    private const string Password = "MotDePasse123";

    private static object Registration(
        string pseudo = "NovaStrike",
        string email = "nova@example.com",
        string password = Password) => new { pseudo, email, password };

    private static async Task<ValidationProblemDetails> Problem(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!;

    private static JsonWebToken Read(string token) => new JsonWebTokenHandler().ReadJsonWebToken(token);

    // ---------- Inscription ----------

    [Fact]
    public async Task Register_CreatesNonAdminAccount_ReturnsTokenAndStoresOnlyABcryptHash()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync("/api/auth/register", Registration());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.True(auth.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.Equal("NovaStrike", auth.User.Pseudo);
        Assert.Equal("nova@example.com", auth.User.Email);
        Assert.False(auth.User.IsAdmin);

        using var scope = api.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.SingleAsync(u => u.Id == auth.User.Id);
        Assert.StartsWith("$2", stored.PasswordHash);
        Assert.DoesNotContain(Password, stored.PasswordHash);
        Assert.False(stored.IsAdmin);
        Assert.False(stored.IsGuest);
    }

    [Fact]
    public async Task Register_ResponseKeepsTheFrontContract()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync("/api/auth/register", Registration());
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.True(json.RootElement.TryGetProperty("accessToken", out _));
        Assert.True(json.RootElement.TryGetProperty("expiresAt", out _));
        var user = json.RootElement.GetProperty("user");
        Assert.Equal(
            new[] { "email", "id", "isAdmin", "pseudo" },
            user.EnumerateObject().Select(property => property.Name).Order());
        Assert.False(json.RootElement.TryGetProperty("passwordHash", out _));
    }

    [Theory]
    [InlineData("ab", "nova@example.com", Password, "Pseudo")]
    [InlineData("", "nova@example.com", Password, "Pseudo")]
    [InlineData("pseudo invalide !", "nova@example.com", Password, "Pseudo")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx", "nova@example.com", Password, "Pseudo")]
    [InlineData("NovaStrike", "pas-un-mail", Password, "Email")]
    [InlineData("NovaStrike", "", Password, "Email")]
    [InlineData("NovaStrike", "nova@example.com", "court", "Password")]
    [InlineData("NovaStrike", "nova@example.com", "", "Password")]
    // 40 caractères mais 80 octets : bcrypt tronquerait au-delà de 72 octets, on refuse.
    [InlineData("NovaStrike", "nova@example.com", "éééééééééééééééééééééééééééééééééééééééé", "Password")]
    public async Task Register_RejectsInvalidFields(string pseudo, string email, string password, string field)
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync("/api/auth/register", Registration(pseudo, email, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, (await Problem(response)).Errors.Keys);
    }

    [Fact]
    public async Task Register_ReportsEveryInvalidFieldAtOnce()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync("/api/auth/register", Registration("a", "x", "y"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(new[] { "Email", "Password", "Pseudo" }, (await Problem(response)).Errors.Keys.Order());
    }

    [Fact]
    public async Task Register_RejectsAnEmptyBody()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync("/api/auth/register", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_RejectsDuplicatePseudo_IgnoringCase()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        api.SeedUser("NovaStrike", email: "first@example.com");

        using var response = await client.PostAsJsonAsync("/api/auth/register", Registration("novastrike", "second@example.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(new[] { "Pseudo" }, (await Problem(response)).Errors.Keys);
    }

    [Fact]
    public async Task Register_RejectsDuplicateEmail_IgnoringCase()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        api.SeedUser("Premier", email: "nova@example.com");

        using var response = await client.PostAsJsonAsync("/api/auth/register", Registration("Second", "NOVA@Example.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(new[] { "Email" }, (await Problem(response)).Errors.Keys);
    }

    [Fact]
    public async Task Register_IgnoresAnAdminFlagSentByTheClient()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { pseudo = "Pirate", email = "pirate@example.com", password = Password, isAdmin = true, role = "admin" });

        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.False(auth.User.IsAdmin);
        Assert.Equal("user", Read(auth.AccessToken).Claims.Single(claim => claim.Type == "role").Value);
    }

    [Fact]
    public async Task Register_ThenLoginWithTheSameCredentials()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        await client.PostAsJsonAsync("/api/auth/register", Registration());
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { pseudo = "NovaStrike", password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---------- Connexion ----------

    [Fact]
    public async Task Login_ByPseudo_IgnoringCase_ReturnsTokenAndUser()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var seeded = api.SeedUser("NovaStrike", Password);

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { pseudo = "  novastrike ", password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(seeded.Id, auth.User.Id);
        Assert.Equal("NovaStrike", auth.User.Pseudo);
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrUnknownPseudo_ReturnsTheSameError()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        api.SeedUser("NovaStrike", Password);

        using var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new { pseudo = "NovaStrike", password = "AutreMotDePasse1" });
        using var unknownPseudo = await client.PostAsJsonAsync("/api/auth/login", new { pseudo = "Inconnu", password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownPseudo.StatusCode);
        // Le traceId change à chaque requête : on compare ce que l'appelant peut exploiter.
        var wrongPasswordProblem = await Problem(wrongPassword);
        var unknownPseudoProblem = await Problem(unknownPseudo);
        Assert.Equal(wrongPasswordProblem.Title, unknownPseudoProblem.Title);
        Assert.Equal(wrongPasswordProblem.Errors["Credentials"], unknownPseudoProblem.Errors["Credentials"]);
        Assert.Equal(new[] { "Credentials" }, wrongPasswordProblem.Errors.Keys);
    }

    [Fact]
    public async Task Login_RejectsGuestsAndAccountsWithAFakeHash()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        api.SeedUser("Invite", Password, isGuest: true);
        // Les comptes du jeu de démonstration avaient des hashs factices : refus propre, pas d'erreur 500.
        api.SeedUser("Ancien", passwordHash: "$2b$12$e3hv...hash1");
        api.SeedUser("SansHash", passwordHash: "");

        foreach (var pseudo in new[] { "Invite", "Ancien", "SansHash" })
        {
            using var response = await client.PostAsJsonAsync("/api/auth/login", new { pseudo, password = Password });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Theory]
    [InlineData("", Password, "Pseudo")]
    [InlineData("NovaStrike", "", "Password")]
    public async Task Login_RequiresBothFields(string pseudo, string password, string field)
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { pseudo, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, (await Problem(response)).Errors.Keys);
    }

    [Fact]
    public async Task Login_TokenCarriesIdPseudoAndRole()
    {
        using var api = new TournamentApi();
        using var client = api.Client();
        var admin = api.SeedUser("Chef", Password, isAdmin: true);
        var player = api.SeedUser("Joueur", Password);

        var adminToken = Read((await Login(client, "Chef")).AccessToken);
        var playerToken = Read((await Login(client, "Joueur")).AccessToken);

        Assert.Equal(admin.Id.ToString(), adminToken.Subject);
        Assert.Equal("admin", adminToken.Claims.Single(claim => claim.Type == "role").Value);
        Assert.Equal("Chef", adminToken.Claims.Single(claim => claim.Type == "name").Value);
        Assert.Equal(player.Id.ToString(), playerToken.Subject);
        Assert.Equal("user", playerToken.Claims.Single(claim => claim.Type == "role").Value);
    }

    private static async Task<AuthResponse> Login(HttpClient client, string pseudo)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { pseudo, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    // ---------- /api/auth/me ----------

    [Fact]
    public async Task Me_RequiresAToken()
    {
        using var api = new TournamentApi();
        using var client = api.Client();

        using var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ReturnsTheUserOfTheToken()
    {
        using var api = new TournamentApi();
        using var anonymous = api.Client();
        var seeded = api.SeedUser("NovaStrike", Password, isAdmin: true);
        using var client = api.Client();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await Login(anonymous, "NovaStrike")).AccessToken);

        using var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = (await response.Content.ReadFromJsonAsync<UserResponse>())!;
        Assert.Equal(new UserResponse(seeded.Id, "NovaStrike", seeded.Email, IsAdmin: true), user);
    }

    [Fact]
    public async Task Me_RejectsTamperedExpiredAndOrphanTokens()
    {
        using var api = new TournamentApi();
        var user = api.SeedUser("NovaStrike", Password);
        var jwtOptions = Options.Create(new JwtOptions { Key = TournamentApi.JwtKey });

        var valid = new JwtTokenService(jwtOptions, TimeProvider.System).Create(user).Value;
        var tampered = valid[..^3] + (valid.EndsWith("AAA") ? "BBB" : "AAA");
        var expired = new JwtTokenService(jwtOptions, new FixedTimeProvider(DateTimeOffset.UtcNow.AddDays(-2))).Create(user).Value;
        var wrongKey = new JwtTokenService(
            Options.Create(new JwtOptions { Key = "une-autre-cle-secrete-de-test-0123456789" }),
            TimeProvider.System).Create(user).Value;
        var orphan = new JwtTokenService(jwtOptions, TimeProvider.System).Create(new User { Id = 9999, Pseudo = "Fantome" }).Value;

        Assert.Equal(HttpStatusCode.OK, await StatusOfMe(api, valid));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMe(api, tampered));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMe(api, expired));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMe(api, wrongKey));
        // Compte supprimé depuis l'émission du jeton.
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMe(api, orphan));
    }

    private static async Task<HttpStatusCode> StatusOfMe(TournamentApi api, string token)
    {
        using var client = api.Client();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/api/auth/me");
        return response.StatusCode;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    // ---------- Protection des routes administrateur ----------

    [Fact]
    public async Task CreateTournament_IsOpenToAnyConnectedAccount()
    {
        using var api = new TournamentApi();
        using var anonymous = api.Client();
        using var player = api.UserClient();
        using var admin = api.AdminClient();
        var payload = TournamentCreationEndpointTests.Payload();

        using var withoutToken = await anonymous.PostAsJsonAsync("/api/tournaments", payload);
        using var asPlayer = await player.PostAsJsonAsync("/api/tournaments", payload);
        using var asAdmin = await admin.PostAsJsonAsync("/api/tournaments", payload);

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.Created, asPlayer.StatusCode);
        Assert.Equal(HttpStatusCode.Created, asAdmin.StatusCode);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("bracket")]
    public async Task StartAndBracket_AreReservedToTheOrganizerAndAdministrators(string action)
    {
        using var api = new TournamentApi();
        using var anonymous = api.Client();
        using var player = api.UserClient();
        using var admin = api.AdminClient();
        var created = await TournamentCreationEndpointTests.Create(admin, TournamentCreationEndpointTests.Payload());
        var route = $"/api/tournaments/{created.Id}/{action}";

        using var withoutToken = await anonymous.PostAsync(route, null);
        using var asPlayer = await player.PostAsync(route, null);

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asPlayer.StatusCode);
    }

    [Fact]
    public async Task AdminRoutes_AcceptAnAdministratorToken()
    {
        using var api = new TournamentApi();
        using var admin = api.AdminClient();

        // Le tournoi n'existe pas : on passe l'authentification et on arrive à la logique métier (404, pas 401/403).
        using var response = await admin.PostAsync("/api/tournaments/999/start", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PublicReads_StayOpenToAnonymousVisitors()
    {
        using var api = new TournamentApi();
        using var anonymous = api.Client();

        using var all = await anonymous.GetAsync("/api/tournaments");
        using var missing = await anonymous.GetAsync("/api/tournaments/999");

        Assert.Equal(HttpStatusCode.OK, all.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
