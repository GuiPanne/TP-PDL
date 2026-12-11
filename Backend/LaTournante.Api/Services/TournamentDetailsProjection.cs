using System.Linq.Expressions;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

internal static class TournamentDetailsProjection
{
    public static readonly Expression<Func<Tournament, TournamentDetailsResponse>> ToDetails =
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
            tournament.Game != null ? tournament.Game.Name : null,
            tournament.IsPublic,
            tournament.OrganizerId);

    /// <summary>Un tournoi privé n'est visible que par son organisateur et les administrateurs.</summary>
    public static IQueryable<Tournament> VisibleTo(this IQueryable<Tournament> tournaments, TournamentViewer viewer)
    {
        if (viewer.IsAdmin)
        {
            return tournaments;
        }

        var userId = viewer.UserId;
        return tournaments.Where(tournament => tournament.IsPublic || (userId != null && tournament.OrganizerId == userId));
    }
}
