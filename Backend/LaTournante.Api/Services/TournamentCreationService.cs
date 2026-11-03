using System.ComponentModel.DataAnnotations;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentCreationException(Dictionary<string, string[]> errors, int statusCode = 400) : Exception("Opération impossible.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;
    public int StatusCode { get; } = statusCode;
    public static TournamentCreationException For(string key, string message, int status = 400) => new(new() { [key] = [message] }, status);
}

public interface ITournamentCreationService
{
    Task<CreatedTournamentResponse> CreateAsync(CreateTournamentRequest request, CancellationToken cancellationToken);
}

public sealed class TournamentCreationService(AppDbContext dbContext, TimeProvider timeProvider) : ITournamentCreationService
{
    public async Task<CreatedTournamentResponse> CreateAsync(CreateTournamentRequest request, CancellationToken cancellationToken)
    {
        Validate(request, timeProvider.GetUtcNow());
        var ids = request.PlayerIds ?? [];
        var count = request.PlayerCount!.Value;
        var players = await dbContext.Set<TournamentPlayer>().AsNoTracking()
            .Where(player => ids.Contains(player.Id)).ToDictionaryAsync(player => player.Id, cancellationToken);
        var missing = ids.Where(id => !players.ContainsKey(id)).ToArray();
        if (missing.Length > 0)
            throw TournamentCreationException.For(nameof(request.PlayerIds), $"Joueurs introuvables : {string.Join(", ", missing)}.");
        var label = request.StatusLabel.Trim().ToLowerInvariant();
        var status = await dbContext.TournamentStatuses.OrderBy(status => status.Id)
            .FirstOrDefaultAsync(status => status.Label.ToLower() == label, cancellationToken)
            ?? throw TournamentCreationException.For("StatusLabel", "Le statut initial doit être configuré en base.", 409);
        var tournament = new Tournament
        {
            Name = request.Name.Trim(), Description = Clean(request.Description),
            StartsAt = ToDatabaseTime(request.StartsAt), EndsAt = ToDatabaseTime(request.EndsAt),
            RegistrationClosesAt = ToDatabaseTime(request.RegistrationClosesAt),
            Category = Clean(request.Category), Game = Clean(request.Game), Location = Clean(request.Location),
            PlayerCount = count, HasGroups = request.HasGroups, HasLosersBracket = request.HasLosersBracket,
            Status = status, IsFinished = false, IsPublic = request.IsPublic,
            Participants = ids.Select((id, index) => new TournamentParticipant { UserId = id, Seed = index + 1 }).ToList()
        };
        if (request.HasGroups)
            for (var i = 0; i < request.GroupCount; i++)
                tournament.Groups.Add(new TournamentGroup
                {
                    Name = TournamentDrawBuilder.GroupName(i), QualifiedPlayerCount = request.QualifiedPerGroup!.Value
                });
        tournament.Brackets.Add(new TournamentBracket { Type = "Winner Bracket" });
        if (request.HasLosersBracket) tournament.Brackets.Add(new TournamentBracket { Type = "Loser Bracket" });
        dbContext.Tournaments.Add(tournament);
        // Un seul SaveChanges : les combats attendent le lancement ou les résultats des poules.
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(tournament.Id, tournament.Name, tournament.Description, tournament.StartsAt, tournament.EndsAt,
            tournament.RegistrationClosesAt, tournament.Category, tournament.Game, tournament.Location,
            status.Label, count, tournament.HasGroups, tournament.HasLosersBracket, tournament.IsPublic,
            ids.Select((id, index) => new CreatedTournamentPlayer(id, players[id].Pseudo, index + 1)).ToArray(),
            Enumerable.Range(1, count).Select(seed => new CreatedTournamentSeed(seed, seed <= ids.Count ? ids[seed - 1] : null, null)).ToArray(),
            tournament.Groups.Select(group => new CreatedTournamentGroup(group.Id, group.Name,
                group.QualifiedPlayerCount, [], [], [])).ToArray(),
            tournament.Brackets.Select(bracket => new CreatedTournamentBracket(bracket.Id, bracket.Type, [])).ToArray());
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static DateTime? ToDatabaseTime(DateTimeOffset? value) => value.HasValue
        ? DateTime.SpecifyKind(value.Value.UtcDateTime, DateTimeKind.Unspecified) : null;

    private static void Validate(CreateTournamentRequest request, DateTimeOffset now)
    {
        var errors = new Dictionary<string, List<string>>();
        void Add(string key, string message)
        {
            if (!errors.TryGetValue(key, out var list)) errors[key] = list = [];
            list.Add(message);
        }
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        foreach (var result in results)
            foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty)) Add(member, result.ErrorMessage!);
        if (string.IsNullOrWhiteSpace(request.Name)) Add(nameof(request.Name), "Le nom est obligatoire.");
        if (request.StartsAt <= now) Add(nameof(request.StartsAt), "La date de début doit être future.");
        if (request.EndsAt <= request.StartsAt) Add(nameof(request.EndsAt), "La fin doit être après le début.");
        if (request.RegistrationClosesAt > request.StartsAt)
            Add(nameof(request.RegistrationClosesAt), "La clôture des inscriptions doit précéder ou égaler le début.");
        if (!string.Equals(request.StatusLabel?.Trim(), "Inscriptions ouvertes", StringComparison.OrdinalIgnoreCase))
            Add(nameof(request.StatusLabel), "Un nouveau tournoi démarre au statut 'Inscriptions ouvertes'.");
        var ids = request.PlayerIds ?? [];
        var count = request.PlayerCount ?? 0;
        if (count is < 2 or > 512) Add(nameof(request.PlayerCount), "Entre 2 et 512 joueurs sont nécessaires.");
        if (ids.Count > count) Add(nameof(request.PlayerIds), "La liste dépasse la capacité du tournoi.");
        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Count)
            Add(nameof(request.PlayerIds), "Les identifiants des joueurs doivent être positifs et uniques.");
        if (request.HasGroups)
        {
            if (request.GroupCount is null or < 1 || request.GroupCount > count / 2)
                Add(nameof(request.GroupCount), "Chaque poule doit prévoir au moins deux joueurs.");
            else if (request.QualifiedPerGroup is null or < 1 || request.QualifiedPerGroup >= count / request.GroupCount ||
                     (long)request.QualifiedPerGroup * request.GroupCount < 2)
                Add(nameof(request.QualifiedPerGroup), "Au moins deux qualifiés au total, et moins de qualifiés que de joueurs par poule.");
        }
        else if (request.GroupCount.HasValue || request.QualifiedPerGroup.HasValue)
            Add(nameof(request.GroupCount), "Les paramètres de poule nécessitent HasGroups=true.");
        if (errors.Count > 0) throw new TournamentCreationException(errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
    }
}
