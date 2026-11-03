using System.ComponentModel.DataAnnotations;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

internal sealed class TournamentCreationValidator
{
    private readonly Dictionary<string, List<string>> _errors = new();

    public void Validate(CreateTournamentRequest request, DateTimeOffset now)
    {
        ValidateDataAnnotations(request);
        ValidateDates(request, now);
        ValidatePlayers(request);
        ValidateGroups(request);

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            AddError(nameof(request.Name), "Le nom est obligatoire.");
        }

        var hasInitialStatus = string.Equals(
            request.StatusLabel?.Trim(),
            "Inscriptions ouvertes",
            StringComparison.OrdinalIgnoreCase);

        if (!hasInitialStatus)
        {
            AddError(nameof(request.StatusLabel), "Un nouveau tournoi démarre au statut 'Inscriptions ouvertes'.");
        }

        if (_errors.Count > 0)
        {
            var errors = _errors.ToDictionary(error => error.Key, error => error.Value.ToArray());
            throw new TournamentException(errors);
        }
    }

    private void ValidateDataAnnotations(CreateTournamentRequest request)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(request);
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);

        foreach (var result in results)
        {
            foreach (var field in result.MemberNames.DefaultIfEmpty(string.Empty))
            {
                AddError(field, result.ErrorMessage!);
            }
        }
    }

    private void ValidateDates(CreateTournamentRequest request, DateTimeOffset now)
    {
        if (request.StartsAt <= now)
        {
            AddError(nameof(request.StartsAt), "La date de début doit être future.");
        }

        if (request.EndsAt <= request.StartsAt)
        {
            AddError(nameof(request.EndsAt), "La fin doit être après le début.");
        }

        if (request.RegistrationClosesAt > request.StartsAt)
        {
            AddError(nameof(request.RegistrationClosesAt), "La clôture des inscriptions doit précéder ou égaler le début.");
        }
    }

    private void ValidatePlayers(CreateTournamentRequest request)
    {
        var playerIds = request.PlayerIds ?? [];
        var capacity = request.PlayerCount ?? 0;

        if (capacity is < 2 or > 512)
        {
            AddError(nameof(request.PlayerCount), "Entre 2 et 512 joueurs sont nécessaires.");
        }

        if (playerIds.Count > capacity)
        {
            AddError(nameof(request.PlayerIds), "La liste dépasse la capacité du tournoi.");
        }

        var hasInvalidId = playerIds.Any(playerId => playerId <= 0);
        var hasDuplicateId = playerIds.Distinct().Count() != playerIds.Count;

        if (hasInvalidId || hasDuplicateId)
        {
            AddError(nameof(request.PlayerIds), "Les identifiants des joueurs doivent être positifs et uniques.");
        }
    }

    private void ValidateGroups(CreateTournamentRequest request)
    {
        if (!request.HasGroups)
        {
            if (request.GroupCount.HasValue || request.QualifiedPerGroup.HasValue)
            {
                AddError(nameof(request.GroupCount), "Les paramètres de poule nécessitent HasGroups=true.");
            }

            return;
        }

        var capacity = request.PlayerCount ?? 0;
        var groupCount = request.GroupCount ?? 0;

        if (groupCount < 1 || groupCount > capacity / 2)
        {
            AddError(nameof(request.GroupCount), "Chaque poule doit prévoir au moins deux joueurs.");
            return;
        }

        var smallestGroupSize = capacity / groupCount;
        var qualifiedPerGroup = request.QualifiedPerGroup ?? 0;
        var totalQualifiers = (long)qualifiedPerGroup * groupCount;

        if (qualifiedPerGroup < 1 || qualifiedPerGroup >= smallestGroupSize || totalQualifiers < 2)
        {
            AddError(nameof(request.QualifiedPerGroup), "Au moins deux qualifiés au total, et moins de qualifiés que de joueurs par poule.");
        }
    }

    private void AddError(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        messages.Add(message);
    }
}
