using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentGenerationService(
    AppDbContext dbContext,
    TournamentDrawBuilder drawBuilder,
    TournamentMatchWriter matchWriter,
    TournamentStore tournamentStore) : ITournamentGenerationService
{
    private enum GenerationStep
    {
        StartTournament,
        AfterGroups
    }

    public Task<GeneratedTournamentResponse> StartAsync(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(tournamentId, GenerationStep.StartTournament, cancellationToken);
    }

    public Task<GeneratedTournamentResponse> GenerateBracketAsync(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(tournamentId, GenerationStep.AfterGroups, cancellationToken);
    }

    private async Task<GeneratedTournamentResponse> ExecuteAsync(
        int tournamentId,
        GenerationStep step,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await tournamentStore.LockAsync(tournamentId, cancellationToken);
        var tournament = await tournamentStore.FindAsync(tournamentId, cancellationToken)
            ?? throw TournamentException.For("Id", "Tournoi introuvable.", 404);

        if (tournament.IsFinished)
        {
            throw TournamentException.Conflict("Le tournoi est terminé.");
        }

        if (step == GenerationStep.StartTournament)
        {
            await StartTournamentAsync(tournament, cancellationToken);
        }
        else
        {
            GenerateQualifiedBracket(tournament);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await CreateResponseAsync(tournament, cancellationToken);
    }

    private async Task StartTournamentAsync(Tournament tournament, CancellationToken cancellationToken)
    {
        if (!HasStatus(tournament, "Inscriptions ouvertes") && !HasStatus(tournament, "En cours"))
        {
            throw TournamentException.Conflict("Le statut du tournoi ne permet pas son lancement.");
        }

        // Un deuxième lancement renvoie le tirage existant sans créer de doublons.
        if (HasStarted(tournament))
        {
            return;
        }

        var playersBySeed = RankRegisteredPlayers(tournament);

        if (tournament.HasGroups)
        {
            GeneratePoolMatches(tournament, playersBySeed);
        }
        else
        {
            GenerateEliminationMatches(tournament, playersBySeed);
        }

        tournament.Status = await dbContext.TournamentStatuses
            .OrderBy(status => status.Id)
            .FirstOrDefaultAsync(status => status.Label.ToLower() == "en cours", cancellationToken)
            ?? throw TournamentException.Conflict("Le statut 'En cours' doit être configuré en base.");
    }

    public void GenerateQualifiedBracket(Tournament tournament)
    {
        if (!tournament.HasGroups || !HasStatus(tournament, "En cours"))
        {
            throw TournamentException.Conflict("Le tournoi doit être lancé et sa phase de poules terminée.");
        }

        if (HasEliminationMatches(tournament))
        {
            return;
        }

        var qualifiedPlayers = PoolStandingsCalculator.RankQualifiers(tournament);
        GenerateEliminationMatches(tournament, qualifiedPlayers);
    }

    private void GeneratePoolMatches(Tournament tournament, Dictionary<int, int> playersBySeed)
    {
        var groups = tournament.Groups.OrderBy(group => group.Id).ToArray();

        if (groups.Length == 0)
        {
            throw TournamentException.Conflict("Les poules ne sont pas configurées.");
        }

        var plan = drawBuilder.Build(
            seeds: playersBySeed.Keys.Order().ToArray(),
            groupCount: groups.Length,
            qualifiersPerGroup: groups[0].QualifiedPlayerCount,
            hasLosersBracket: tournament.HasLosersBracket,
            includeBrackets: false);

        matchWriter.WriteGroups(tournament, plan.Groups, playersBySeed);
    }

    private void GenerateEliminationMatches(Tournament tournament, Dictionary<int, int> playersBySeed)
    {
        var plan = drawBuilder.Build(
            seeds: playersBySeed.Keys.Order().ToArray(),
            groupCount: null,
            qualifiersPerGroup: null,
            hasLosersBracket: tournament.HasLosersBracket);

        foreach (var bracket in plan.Brackets)
        {
            if (!tournament.Brackets.Any(existing => existing.Type == bracket.Type))
            {
                throw TournamentException.Conflict($"Arbre manquant : {bracket.Type}.");
            }
        }

        matchWriter.WriteElimination(tournament, plan.Brackets, playersBySeed);
    }

    private static Dictionary<int, int> RankRegisteredPlayers(Tournament tournament)
    {
        var players = tournament.Participants.OrderBy(player => player.Seed).ToArray();
        var isRegistrationComplete = players.Length == tournament.PlayerCount;
        var hasInvalidSeed = players.Any(player => player.Seed is null or < 1);
        var hasDuplicateSeed = players.Select(player => player.Seed).Distinct().Count() != players.Length;

        if (!isRegistrationComplete || hasInvalidSeed || hasDuplicateSeed)
        {
            throw TournamentException.Conflict(
                "Tous les joueurs doivent être inscrits avec des seeds positifs et distincts avant le lancement.");
        }

        return players
            .Select((player, index) => (Seed: index + 1, player.UserId))
            .ToDictionary(player => player.Seed, player => player.UserId);
    }

    private async Task<GeneratedTournamentResponse> CreateResponseAsync(
        Tournament tournament,
        CancellationToken cancellationToken)
    {
        var routes = await tournamentStore.LoadRoutesAsync(tournament, cancellationToken);
        return TournamentResponseMapper.ForGeneration(tournament, routes.Winners, routes.Losers);
    }

    private static bool HasStatus(Tournament tournament, string label)
    {
        return string.Equals(tournament.Status.Label, label, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasStarted(Tournament tournament)
    {
        return tournament.Groups.Any(group => group.Matches.Count > 0) || HasEliminationMatches(tournament);
    }

    private static bool HasEliminationMatches(Tournament tournament)
    {
        return tournament.Brackets.Any(bracket => bracket.Matches.Count > 0);
    }
}
