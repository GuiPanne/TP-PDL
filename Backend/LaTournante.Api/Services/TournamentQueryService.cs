using System.Linq.Expressions;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentQueryService(AppDbContext dbContext) : ITournamentQueryService
{
    // Les tournois privés ne sont jamais exposés : ni dans la liste, ni par leur identifiant.
    public async Task<IReadOnlyList<TournamentDetailsResponse>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.IsPublic)
            .OrderBy(tournament => tournament.StartsAt ?? DateTime.MaxValue)
            .ThenBy(tournament => tournament.Name)
            .Select(ToDetails)
            .ToListAsync(cancellationToken);

    public async Task<TournamentDetailsResponse?> GetPublicByIdAsync(int id, CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == id && tournament.IsPublic)
            .Select(ToDetails)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TournamentPlayerResponse>?> GetPlayersAsync(int id, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Tournaments.AnyAsync(tournament => tournament.Id == id && tournament.IsPublic, cancellationToken);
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

    private static readonly Expression<Func<Tournament, TournamentDetailsResponse>> ToDetails =
        tournament => new TournamentDetailsResponse(
            tournament.Id,
            tournament.Name,
            tournament.Description,
            tournament.StartsAt,
            tournament.IsFinished,
            tournament.PlayerCount,
            tournament.HasGroups,
            tournament.HasLosersBracket,
            tournament.EndsAt,
            tournament.Status.Label,
            tournament.Participants.Count,
            tournament.GameId,
            tournament.Game != null ? tournament.Game.Name : null);
}
