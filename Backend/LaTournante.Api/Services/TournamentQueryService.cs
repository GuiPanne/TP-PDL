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
            tournament.Status.Label);
}
