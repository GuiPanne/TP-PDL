using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class MatchResultService(
    AppDbContext dbContext,
    TournamentStore tournamentStore,
    ITournamentGenerationService generationService,
    TournamentMatchWriter matchWriter,
    TimeProvider timeProvider) : IMatchResultService
{
    public async Task SetWinnerAsync(int matchId, int winnerUserId, CancellationToken cancellationToken)
    {
        var tournamentId = await tournamentStore.FindTournamentIdForMatchAsync(matchId, cancellationToken)
            ?? throw TournamentException.For("Match", "Match introuvable.", 404);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await tournamentStore.LockAsync(tournamentId, cancellationToken);

        var tournament = await tournamentStore.FindAsync(tournamentId, cancellationToken)
            ?? throw TournamentException.For("Tournament", "Tournoi introuvable.", 404);
        var match = tournament.GetMatches().SingleOrDefault(match => match.Id == matchId)
            ?? throw TournamentException.For("Match", "Match introuvable.", 404);

        var winner = ValidateResult(tournament, match, winnerUserId);
        var loser = match.Players.Single(player => player.UserId != winnerUserId);
        var playedAt = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

        match.PlayerOneWon = winner.Slot == 1;
        match.PlayerTwoWon = winner.Slot == 2;
        match.ScheduledAt = playedAt;

        if (match.GroupId.HasValue)
        {
            GenerateBracketWhenPoolsEnd(tournament);
        }
        else
        {
            var routes = await tournamentStore.LoadRoutesAsync(tournament, cancellationToken);
            var progression = new MatchProgression(matchWriter);
            var completion = progression.Advance(tournament, match, winner, loser, routes);

            if (completion is not null)
            {
                await FinishTournamentAsync(tournament, completion, playedAt, cancellationToken);
            }
        }

        // Le résultat, les qualifications, les joueurs avancés et la clôture sont enregistrés ensemble.
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static MatchPlayer ValidateResult(Tournament tournament, TournamentMatch match, int winnerUserId)
    {
        if (tournament.IsFinished || !string.Equals(tournament.Status.Label, "En cours", StringComparison.OrdinalIgnoreCase))
        {
            throw TournamentException.For("Match", "Le tournoi doit être en cours pour enregistrer un résultat.");
        }

        if (match.IsBye || match.PlayerOneWon == true || match.PlayerTwoWon == true)
        {
            throw TournamentException.For("Match", "Ce match a déjà un résultat.");
        }

        var players = match.Players.OrderBy(player => player.Slot).ToArray();
        if (!MatchResultRules.HasTwoPlayers(players))
        {
            throw TournamentException.For("Match", "Le match n'est pas prêt : deux joueurs sont nécessaires.");
        }

        var registeredIds = tournament.Participants.Select(player => player.UserId).ToHashSet();
        if (players.Any(player => !registeredIds.Contains(player.UserId)))
        {
            throw TournamentException.For("Match", "Les deux joueurs doivent être inscrits au tournoi.");
        }

        if (!match.GroupId.HasValue && tournament.HasGroups &&
            tournament.Groups.SelectMany(group => group.Matches).Any(game => !MatchResultRules.WinnerSlot(game).HasValue))
        {
            throw TournamentException.For("Match", "La phase de poules n'est pas terminée.");
        }

        return players.SingleOrDefault(player => player.UserId == winnerUserId)
            ?? throw TournamentException.For("WinnerUserId", "Le vainqueur doit être l'un des deux joueurs du match.");
    }

    private void GenerateBracketWhenPoolsEnd(Tournament tournament)
    {
        var poolMatches = tournament.Groups.SelectMany(group => group.Matches);
        if (poolMatches.All(match => MatchResultRules.WinnerSlot(match).HasValue))
        {
            generationService.GenerateQualifiedBracket(tournament);
        }
    }

    private async Task FinishTournamentAsync(
        Tournament tournament,
        MatchProgression.Completion completion,
        DateTime playedAt,
        CancellationToken cancellationToken)
    {
        var finalStatus = await dbContext.TournamentStatuses.OrderBy(status => status.Id)
            .FirstOrDefaultAsync(status => status.Label.ToLower() == "terminé", cancellationToken)
            ?? throw TournamentException.Conflict("Le statut 'Terminé' doit être configuré en base.");

        foreach (var player in tournament.Participants.Where(player => player.FinalRank is 1 or 2))
        {
            player.FinalRank = null;
        }

        tournament.Participants.Single(player => player.UserId == completion.WinnerUserId).FinalRank = 1;
        tournament.Participants.Single(player => player.UserId == completion.RunnerUpUserId).FinalRank = 2;
        tournament.IsFinished = true;
        tournament.Status = finalStatus;
        tournament.EndsAt = playedAt;
    }
}
