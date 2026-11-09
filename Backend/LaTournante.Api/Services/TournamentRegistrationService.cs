using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentRegistrationService(AppDbContext dbContext, TimeProvider clock) : ITournamentRegistrationService
{
    private const string OpenStatus = "Inscriptions ouvertes";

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

        EnsureRegistrationIsOpen(tournament, clock.GetUtcNow().UtcDateTime);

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

    private static void EnsureRegistrationIsOpen(Tournament tournament, DateTime now)
    {
        var isOpen = !tournament.IsFinished
            && string.Equals(tournament.Status.Label, OpenStatus, StringComparison.OrdinalIgnoreCase);

        if (!isOpen)
        {
            throw TournamentException.Conflict("Les inscriptions de ce tournoi sont closes.");
        }

        // Les dates sont stockées en UTC, sans fuseau.
        if (tournament.RegistrationClosesAt is { } closesAt && closesAt <= now)
        {
            throw TournamentException.Conflict("La date limite d'inscription est passée.");
        }

        if (tournament.StartsAt is { } startsAt && startsAt <= now)
        {
            throw TournamentException.Conflict("Le tournoi a déjà commencé.");
        }
    }
}
