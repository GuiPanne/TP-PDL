using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentCreationService(
    AppDbContext dbContext,
    TimeProvider timeProvider) : ITournamentCreationService
{
    public async Task<CreatedTournamentResponse> CreateAsync(
        CreateTournamentRequest request,
        int organizerId,
        CancellationToken cancellationToken)
    {
        var validator = new TournamentCreationValidator();
        validator.Validate(request, timeProvider.GetUtcNow());

        var playerIds = request.PlayerIds ?? [];
        var players = await LoadPlayersAsync(playerIds, cancellationToken);
        var initialStatus = await LoadInitialStatusAsync(request.StatusLabel, cancellationToken);
        var game = await LoadGameAsync(request.GameId!.Value, cancellationToken);

        var tournament = CreateTournament(request, initialStatus, game);
        tournament.OrganizerId = organizerId;
        AddGroups(tournament, request);
        AddBrackets(tournament);

        dbContext.Tournaments.Add(tournament);

        // EF enregistre toute la configuration dans une seule transaction.
        await dbContext.SaveChangesAsync(cancellationToken);

        return TournamentResponseMapper.ForCreation(tournament, players);
    }

    private async Task<Dictionary<int, User>> LoadPlayersAsync(
        IReadOnlyList<int> playerIds,
        CancellationToken cancellationToken)
    {
        var players = await dbContext.Set<User>()
            .AsNoTracking()
            .Where(player => playerIds.Contains(player.Id))
            .ToDictionaryAsync(player => player.Id, cancellationToken);

        var missingIds = playerIds.Where(playerId => !players.ContainsKey(playerId)).ToArray();

        if (missingIds.Length > 0)
        {
            throw TournamentException.For(
                nameof(CreateTournamentRequest.PlayerIds),
                $"Joueurs introuvables : {string.Join(", ", missingIds)}.");
        }

        return players;
    }

    private async Task<Game> LoadGameAsync(int gameId, CancellationToken cancellationToken)
    {
        var game = await dbContext.Games.FindAsync([gameId], cancellationToken);

        if (game is null)
        {
            throw TournamentException.For(
                nameof(CreateTournamentRequest.GameId),
                "Ce jeu n'existe pas dans la liste des jeux.");
        }

        return game;
    }

    private async Task<TournamentStatus> LoadInitialStatusAsync(
        string statusLabel,
        CancellationToken cancellationToken)
    {
        var normalizedLabel = statusLabel.Trim().ToLowerInvariant();

        var status = await dbContext.TournamentStatuses
            .OrderBy(status => status.Id)
            .FirstOrDefaultAsync(status => status.Label.ToLower() == normalizedLabel, cancellationToken);

        if (status is null)
        {
            throw TournamentException.For(
                nameof(CreateTournamentRequest.StatusLabel),
                "Le statut initial doit être configuré en base.",
                409);
        }

        return status;
    }

    private static Tournament CreateTournament(
        CreateTournamentRequest request,
        TournamentStatus initialStatus,
        Game game)
    {
        var playerIds = request.PlayerIds ?? [];

        return new Tournament
        {
            Name = request.Name.Trim(),
            Description = CleanText(request.Description),
            StartsAt = ToDatabaseTime(request.StartsAt),
            EndsAt = ToDatabaseTime(request.EndsAt),
            RegistrationClosesAt = ToDatabaseTime(request.RegistrationClosesAt),
            Game = game,
            Location = CleanText(request.Location),
            PlayerCount = request.PlayerCount!.Value,
            HasGroups = request.HasGroups,
            HasLosersBracket = request.HasLosersBracket,
            Status = initialStatus,
            IsFinished = false,
            IsPublic = request.IsPublic,
            Participants = playerIds.Select((playerId, index) => new TournamentParticipant
            {
                UserId = playerId,
                Seed = index + 1
            }).ToList()
        };
    }

    private static void AddGroups(Tournament tournament, CreateTournamentRequest request)
    {
        if (!request.HasGroups)
        {
            return;
        }

        for (var index = 0; index < request.GroupCount; index++)
        {
            tournament.Groups.Add(new TournamentGroup
            {
                Name = TournamentDrawBuilder.GroupName(index),
                QualifiedPlayerCount = request.QualifiedPerGroup!.Value
            });
        }
    }

    private static void AddBrackets(Tournament tournament)
    {
        tournament.Brackets.Add(new TournamentBracket { Type = "Winner Bracket" });

        if (tournament.HasLosersBracket)
        {
            tournament.Brackets.Add(new TournamentBracket { Type = "Loser Bracket" });
        }
    }

    private static string? CleanText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DateTime? ToDatabaseTime(DateTimeOffset? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return DateTime.SpecifyKind(value.Value.UtcDateTime, DateTimeKind.Unspecified);
    }
}
