using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class UserTournamentService(AppDbContext dbContext) : IUserTournamentService
{
    public async Task<IReadOnlyList<TournamentDetailsResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken) =>
        await ToResponses(TournamentsOf(userId), cancellationToken);

    // « À venir » = pas encore lancé : ni terminé, ni en cours (les inscriptions peuvent encore être ouvertes ou closes).
    public async Task<IReadOnlyList<TournamentDetailsResponse>> GetUpcomingForUserAsync(int userId, CancellationToken cancellationToken) =>
        await ToResponses(
            TournamentsOf(userId).Where(tournament =>
                !tournament.IsFinished
                && tournament.Status.Label != TournamentRules.RunningStatus
                && tournament.Status.Label != TournamentRules.FinishedStatus),
            cancellationToken);

    private IQueryable<Tournament> TournamentsOf(int userId) =>
        dbContext.TournamentParticipants
            .AsNoTracking()
            .Where(participant => participant.UserId == userId)
            .Select(participant => participant.Tournament);

    private static async Task<IReadOnlyList<TournamentDetailsResponse>> ToResponses(
        IQueryable<Tournament> tournaments,
        CancellationToken cancellationToken) =>
        await tournaments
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
                tournament.Participants.Count,
                tournament.GameId,
                tournament.Game != null ? tournament.Game.Name : null))
            .ToListAsync(cancellationToken);
}