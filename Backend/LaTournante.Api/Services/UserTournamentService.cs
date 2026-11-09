using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class UserTournamentService(AppDbContext dbContext) : IUserTournamentService
{
    public async Task<IReadOnlyList<TournamentDetailsResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken) =>
        await dbContext.TournamentParticipants
            .AsNoTracking()
            .Where(participant => participant.UserId == userId)
            .Select(participant => participant.Tournament)
            .OrderBy(tournament => tournament.StartsAt ?? DateTime.MaxValue)
            .ThenBy(tournament => tournament.Name)
            .Select(tournament => new TournamentDetailsResponse(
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
                tournament.Participants.Count))
            .ToListAsync(cancellationToken);
}
