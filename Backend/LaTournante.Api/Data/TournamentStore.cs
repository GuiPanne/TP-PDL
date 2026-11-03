using LaTournante.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Data;

public sealed record TournamentRoutes(
    IReadOnlyList<WinnerRoute> Winners,
    IReadOnlyList<LoserRoute> Losers);

public sealed class TournamentStore(AppDbContext dbContext)
{
    public Task<Tournament?> FindAsync(int tournamentId, CancellationToken cancellationToken)
    {
        return dbContext.Tournaments
            .AsSplitQuery()
            .Include(tournament => tournament.Status)
            .Include(tournament => tournament.Participants)
            .Include(tournament => tournament.Groups).ThenInclude(group => group.Players)
            .Include(tournament => tournament.Groups).ThenInclude(group => group.Matches).ThenInclude(match => match.Players)
            .Include(tournament => tournament.Brackets).ThenInclude(bracket => bracket.Matches)
                .ThenInclude(entry => entry.Match).ThenInclude(match => match.Players)
            .SingleOrDefaultAsync(tournament => tournament.Id == tournamentId, cancellationToken);
    }

    public async Task<TournamentRoutes> LoadRoutesAsync(Tournament tournament, CancellationToken cancellationToken)
    {
        var groupMatchIds = dbContext.Set<TournamentMatch>()
            .Where(match => match.Group != null && match.Group.TournamentId == tournament.Id)
            .Select(match => match.Id);
        var bracketMatchIds = dbContext.Set<BracketMatch>()
            .Where(entry => entry.Bracket.TournamentId == tournament.Id)
            .Select(entry => entry.MatchId);
        var matchIds = groupMatchIds.Union(bracketMatchIds);

        var winners = await dbContext.Set<WinnerRoute>()
            .Where(route => matchIds.Contains(route.SourceMatchId))
            .ToListAsync(cancellationToken);

        var losers = await dbContext.Set<LoserRoute>()
            .Where(route => matchIds.Contains(route.SourceMatchId))
            .ToListAsync(cancellationToken);

        return new TournamentRoutes(winners, losers);
    }
}
