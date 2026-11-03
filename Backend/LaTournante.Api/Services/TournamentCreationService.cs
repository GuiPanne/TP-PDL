using System.ComponentModel.DataAnnotations;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentCreationException(Dictionary<string, string[]> errors, int statusCode = 400) : Exception("Création du tournoi impossible.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;
    public int StatusCode { get; } = statusCode;
}

public interface ITournamentCreationService
{
    Task<CreatedTournamentResponse> CreateAsync(CreateTournamentRequest request, CancellationToken cancellationToken);
}

public sealed class TournamentCreationService(
    AppDbContext dbContext, TournamentDrawBuilder drawBuilder, TimeProvider timeProvider) : ITournamentCreationService
{
    public async Task<CreatedTournamentResponse> CreateAsync(CreateTournamentRequest request, CancellationToken cancellationToken)
    {
        Validate(request, timeProvider.GetUtcNow());
        var ids = request.PlayerIds!;
        var players = await dbContext.Set<TournamentPlayer>().AsNoTracking()
            .Where(player => ids.Contains(player.Id)).ToDictionaryAsync(player => player.Id, cancellationToken);
        var missing = ids.Where(id => !players.ContainsKey(id)).ToArray();
        if (missing.Length > 0)
            throw Error(nameof(request.PlayerIds), $"Joueurs introuvables : {string.Join(", ", missing)}.");

        var status = await dbContext.TournamentStatuses
            .OrderBy(status => status.Id)
            .FirstOrDefaultAsync(status => status.Label.ToLower() == "inscriptions ouvertes", cancellationToken)
            ?? throw Error("Status", "Le statut initial 'Inscriptions ouvertes' doit être configuré en base.", 409);
        var draw = drawBuilder.Build(ids, request.HasGroups ? request.GroupCount : null,
            request.QualifiedPlayersPerGroup, request.HasLosersBracket);
        var tournament = new Tournament
        {
            Name = request.Name.Trim(), Description = Clean(request.Description),
            StartsAt = ToDatabaseTime(request.StartsAt), EndsAt = ToDatabaseTime(request.EndsAt),
            RegistrationClosesAt = ToDatabaseTime(request.RegistrationClosesAt),
            Category = Clean(request.Category), Game = Clean(request.Game), Location = Clean(request.Location),
            PlayerCount = ids.Count, HasGroups = request.HasGroups, HasLosersBracket = request.HasLosersBracket,
            Status = status, IsFinished = false, IsPublic = request.IsPublic,
            Participants = ids.Select((id, index) => new TournamentParticipant { UserId = id, Seed = index + 1 }).ToList()
        };
        var groups = draw.Groups.ToDictionary(group => group.Index, group => new TournamentGroup
        {
            Name = group.Name, QualifiedPlayerCount = request.QualifiedPlayersPerGroup!.Value,
            Tournament = tournament,
            Players = group.PlayerIds.Select(id => new GroupPlayer { UserId = id }).ToList()
        });
        tournament.Groups = groups.Values.ToList();
        var matches = new Dictionary<int, TournamentMatch>();
        foreach (var group in draw.Groups)
            foreach (var match in group.Matches)
            {
                var entity = ToMatch(match);
                entity.Group = groups[group.Index];
                entity.GroupRound = match.Round;
                entity.GroupPosition = match.Position;
                groups[group.Index].Matches.Add(entity);
                matches.Add(match.Key, entity);
            }
        var brackets = new Dictionary<string, TournamentBracket>();
        foreach (var bracket in draw.Brackets)
        {
            var entity = new TournamentBracket { Type = bracket.Type, Tournament = tournament };
            foreach (var match in bracket.Matches)
            {
                var game = ToMatch(match);
                matches.Add(match.Key, game);
                entity.Matches.Add(new BracketMatch { Match = game, Round = match.Round, Position = match.Position });
            }
            brackets.Add(bracket.Type, entity);
        }
        tournament.Brackets = brackets.Values.ToList();
        dbContext.Tournaments.Add(tournament);
        foreach (var match in draw.Groups.SelectMany(group => group.Matches).Concat(draw.Brackets.SelectMany(bracket => bracket.Matches)))
        {
            Connect(match.SlotOne, match.Key, "slot_1");
            Connect(match.SlotTwo, match.Key, "slot_2");
        }
        // Un seul SaveChanges : tournoi, inscriptions et graphe sont enregistrés atomiquement.
        await dbContext.SaveChangesAsync(cancellationToken);

        CreatedMatchSlot ToSlot(DrawSlot slot) => new(slot.Source, slot.PlayerId,
            slot.MatchKey is int key ? matches[key].Id : null,
            slot.GroupIndex is int index ? groups[index].Id : null, slot.GroupRank);
        CreatedTournamentMatch ToResponse(DrawMatch match) => new(matches[match.Key].Id, match.Round,
            match.Position, match.IsConditional, ToSlot(match.SlotOne), ToSlot(match.SlotTwo));
        return new(tournament.Id, tournament.Name, tournament.Description, tournament.StartsAt, tournament.EndsAt,
            tournament.RegistrationClosesAt, tournament.Category, tournament.Game, tournament.Location,
            status.Label, ids.Count, tournament.HasGroups, tournament.HasLosersBracket, tournament.IsPublic,
            ids.Select((id, index) => new CreatedTournamentPlayer(id, players[id].Pseudo, index + 1)).ToList(),
            draw.Groups.Select(group => new CreatedTournamentGroup(groups[group.Index].Id, group.Name,
                request.QualifiedPlayersPerGroup!.Value, group.PlayerIds, group.Matches.Select(ToResponse).ToList())).ToList(),
            draw.Brackets.Select(bracket => new CreatedTournamentBracket(brackets[bracket.Type].Id,
                bracket.Type, bracket.Matches.Select(ToResponse).ToList())).ToList());

        void Connect(DrawSlot slot, int target, string position)
        {
            switch (slot.Source)
            {
                case "player":
                    matches[target].Players.Add(new MatchPlayer { UserId = slot.PlayerId!.Value, Slot = position == "slot_1" ? 1 : 2 });
                    break;
                case "winner":
                    dbContext.Add(new WinnerRoute { Source = matches[slot.MatchKey!.Value], Target = matches[target], Slot = position });
                    break;
                case "loser":
                    dbContext.Add(new LoserRoute { Source = matches[slot.MatchKey!.Value], Target = matches[target], Slot = position });
                    break;
                case "group":
                    dbContext.Add(new GroupQualificationRoute { Group = groups[slot.GroupIndex!.Value], Rank = slot.GroupRank!.Value,
                        Match = matches[target], Slot = position });
                    break;
            }
        }
    }

    private static TournamentMatch ToMatch(DrawMatch match) => new() { IsConditional = match.IsConditional };
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static DateTime? ToDatabaseTime(DateTimeOffset? value) => value.HasValue
        ? DateTime.SpecifyKind(value.Value.UtcDateTime, DateTimeKind.Unspecified) : null;
    private static TournamentCreationException Error(string key, string message, int status = 400) => new(new() { [key] = [message] }, status);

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
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length < 2)
            Add(nameof(request.Name), "Le nom doit contenir entre 2 et 50 caractères.");
        if (request.StartsAt <= now) Add(nameof(request.StartsAt), "La date de début doit être future.");
        if (request.EndsAt <= request.StartsAt) Add(nameof(request.EndsAt), "La fin doit être après le début.");
        if (request.RegistrationClosesAt > request.StartsAt)
            Add(nameof(request.RegistrationClosesAt), "La clôture des inscriptions doit précéder ou égaler le début.");
        var ids = request.PlayerIds ?? [];
        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Count)
            Add(nameof(request.PlayerIds), "Les identifiants des joueurs doivent être positifs et uniques.");
        if (request.HasGroups)
        {
            if (request.GroupCount is null or < 1 || request.GroupCount > ids.Count / 2)
                Add(nameof(request.GroupCount), "Chaque poule doit contenir au moins deux joueurs.");
            else if (request.QualifiedPlayersPerGroup is null or < 1 ||
                     request.QualifiedPlayersPerGroup >= ids.Count / request.GroupCount ||
                     (long)request.QualifiedPlayersPerGroup * request.GroupCount < 2)
                Add(nameof(request.QualifiedPlayersPerGroup), "Il faut au moins deux qualifiés au total et au moins un joueur éliminé par poule.");
        }
        else if (request.GroupCount.HasValue || request.QualifiedPlayersPerGroup.HasValue)
            Add(nameof(request.GroupCount), "Les paramètres de poule nécessitent HasGroups=true.");
        if (errors.Count > 0) throw new TournamentCreationException(errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
    }
}
