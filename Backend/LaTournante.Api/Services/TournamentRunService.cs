using System.Data;
using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentRunService(AppDbContext dbContext, TournamentStore tournamentStore) : ITournamentRunService
{
    public async Task<TournamentRunResponse> GetAsync(int tournamentId, CancellationToken cancellationToken)
    {
        var isolation = dbContext.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL"
            ? IsolationLevel.RepeatableRead
            : IsolationLevel.Serializable;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(isolation, cancellationToken);
        var tournament = await tournamentStore.FindAsync(tournamentId, cancellationToken);

        if (tournament is null || !tournament.IsPublic)
        {
            throw TournamentException.For("Id", "Tournoi introuvable.", 404);
        }

        var playerIds = tournament.Participants.Select(player => player.UserId)
            .Concat(tournament.Groups.SelectMany(group => group.Players).Select(player => player.UserId))
            .Concat(tournament.GetMatches().SelectMany(match => match.Players).Select(player => player.UserId))
            .Distinct()
            .ToArray();

        var players = await dbContext.Set<TournamentPlayer>()
            .Where(player => playerIds.Contains(player.Id))
            .ToDictionaryAsync(player => player.Id, cancellationToken);

        var routes = await tournamentStore.LoadRoutesAsync(tournament, cancellationToken);
        var response = TournamentRunMapper.Map(tournament, players, routes);

        await transaction.CommitAsync(cancellationToken);
        return response;
    }
}
