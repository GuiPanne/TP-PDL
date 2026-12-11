using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentQueryService(AppDbContext dbContext) : ITournamentQueryService
{
    // La liste publique n'expose jamais les tournois privés, même à leur organisateur.
    public async Task<IReadOnlyList<TournamentDetailsResponse>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.IsPublic)
            .OrderBy(tournament => tournament.StartsAt ?? DateTime.MaxValue)
            .ThenBy(tournament => tournament.Name)
            .Select(TournamentDetailsProjection.ToDetails)
            .ToListAsync(cancellationToken);

    public async Task<TournamentDetailsResponse?> GetByIdAsync(int id, TournamentViewer viewer, CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .AsNoTracking()
            .VisibleTo(viewer)
            .Where(tournament => tournament.Id == id)
            .Select(TournamentDetailsProjection.ToDetails)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TournamentPlayerResponse>?> GetPlayersAsync(
        int id,
        TournamentViewer viewer,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Tournaments.VisibleTo(viewer).AnyAsync(tournament => tournament.Id == id, cancellationToken);
        if (!exists)
        {
            return null;
        }

        return await dbContext.TournamentParticipants
            .AsNoTracking()
            .Where(participant => participant.TournamentId == id)
            .Join(dbContext.Users, participant => participant.UserId, user => user.Id,
                (participant, user) => new { participant.Seed, user.Id, user.Pseudo, user.IsGuest })
            // Les inscrits sans seed (cas de données anciennes) passent après les autres.
            .OrderBy(player => player.Seed == null)
            .ThenBy(player => player.Seed)
            .ThenBy(player => player.Pseudo)
            .Select(player => new TournamentPlayerResponse(player.Id, player.Pseudo ?? string.Empty, player.Seed, player.IsGuest))
            .ToListAsync(cancellationToken);
    }
}
