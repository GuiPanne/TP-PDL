using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class OpenTournamentService(AppDbContext dbContext) : IOpenTournamentService
{
    public async Task<IReadOnlyList<OpenTournamentResponse>> GetOpenAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

        return await dbContext.Tournaments
            .AsNoTracking()
            .Where(tournament =>
                tournament.IsPublic &&
                tournament.Status.Label.ToLower() == "inscriptions ouvertes" &&
                (!tournament.StartsAt.HasValue || tournament.StartsAt.Value >= now))
            .OrderBy(tournament => tournament.StartsAt ?? DateTime.MaxValue)
            .ThenBy(tournament => tournament.Name)
            .Select(tournament => new OpenTournamentResponse(
                tournament.Id,
                tournament.Name,
                tournament.Description,
                tournament.StartsAt,
                tournament.PlayerCount,
                tournament.EndsAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<TournamentDetailsResponse?> GetPublicByIdAsync(int id, CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == id && tournament.IsPublic)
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
                tournament.Status.Label))
            .SingleOrDefaultAsync(cancellationToken);
}
