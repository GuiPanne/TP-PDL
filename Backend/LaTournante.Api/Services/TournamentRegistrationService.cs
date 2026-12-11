using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentRegistrationService(AppDbContext dbContext, TimeProvider clock) : ITournamentRegistrationService
{
    public async Task<TournamentRegistrationResponse> JoinAsync(
        int tournamentId,
        int userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Deux inscriptions simultanées ne doivent ni dépasser la capacité ni obtenir le même seed.
        await dbContext.LockTournamentAsync(tournamentId, cancellationToken);

        var tournament = await dbContext.Tournaments
            .Include(t => t.Status)
            .Include(t => t.Participants)
            .SingleOrDefaultAsync(t => t.Id == tournamentId && t.IsPublic, cancellationToken)
            ?? throw TournamentException.For("Id", "Tournoi introuvable.", 404);

        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || user.IsGuest)
        {
            throw TournamentException.For("User", "Compte introuvable.", 404);
        }

        TournamentRules.EnsureRegistrationIsOpen(tournament, clock.GetUtcNow().UtcDateTime);

        if (tournament.Participants.Any(p => p.UserId == userId))
        {
            throw TournamentException.Conflict("Tu es déjà inscrit à ce tournoi.");
        }

        if (tournament.Participants.Count >= tournament.PlayerCount)
        {
            throw TournamentException.Conflict("Le tournoi est complet.");
        }

        // Le lancement exige des seeds positifs et distincts : le nouvel inscrit prend la place suivante.
        var seed = (tournament.Participants.Max(p => p.Seed) ?? 0) + 1;
        tournament.Participants.Add(new TournamentParticipant { TournamentId = tournament.Id, UserId = userId, Seed = seed });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new TournamentRegistrationResponse(tournament.Id, userId, seed, tournament.Participants.Count, tournament.PlayerCount);
    }

    public async Task LeaveAsync(int tournamentId, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.LockTournamentAsync(tournamentId, cancellationToken);

        var tournament = await dbContext.Tournaments
            .Include(t => t.Status)
            .Include(t => t.Participants)
            .SingleOrDefaultAsync(t => t.Id == tournamentId && t.IsPublic, cancellationToken)
            ?? throw TournamentException.For("Id", "Tournoi introuvable.", 404);

        TournamentRules.EnsureRegistrationIsOpen(tournament, clock.GetUtcNow().UtcDateTime);

        var participant = tournament.Participants.SingleOrDefault(p => p.UserId == userId)
            ?? throw TournamentException.For("UserId", "Tu n'es pas inscrit à ce tournoi.", 404);

        // Les seeds restent 1..N sans trou : le lancement l'exige.
        foreach (var other in tournament.Participants.Where(p => p.Seed > participant.Seed))
        {
            other.Seed--;
        }

        tournament.Participants.Remove(participant);
        dbContext.TournamentParticipants.Remove(participant);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
