using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class UserTournamentService(AppDbContext dbContext) : IUserTournamentService
{
    public async Task<IReadOnlyList<UserTournamentResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken) =>
        await dbContext.TournamentParticipants
            .AsNoTracking()
            .Where(participant => participant.UserId == userId)
            .OrderBy(participant => participant.Tournament.StartsAt ?? DateTime.MaxValue)
            .ThenBy(participant => participant.Tournament.Name)
            .Select(participant => new UserTournamentResponse(
                participant.Tournament.Id,
                participant.Tournament.Name,
                participant.Tournament.Description,
                participant.Tournament.StartsAt,
                participant.Tournament.IsFinished,
                participant.Tournament.PlayerCount,
                participant.Tournament.HasGroups,
                participant.Tournament.HasLosersBracket,
                participant.Tournament.EndsAt,
                participant.Tournament.Status.Label,
                participant.Tournament.Participants.Count,
                participant.Tournament.IsPublic,
                participant.Tournament.OrganizerId,
                participant.Tournament.Category,
                participant.Seed,
                participant.FinalRank))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TournamentDetailsResponse>> GetCreatedByAsync(int userId, CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.OrganizerId == userId)
            .OrderBy(tournament => tournament.StartsAt ?? DateTime.MaxValue)
            .ThenBy(tournament => tournament.Name)
            .Select(TournamentDetailsProjection.ToDetails)
            .ToListAsync(cancellationToken);
}
