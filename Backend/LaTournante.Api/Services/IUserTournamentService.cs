using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface IUserTournamentService
{
    Task<IReadOnlyList<TournamentDetailsResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken);

    /// <summary>Tournois auxquels le joueur est inscrit et qui n'ont pas encore été lancés, du plus proche au plus lointain.</summary>
    Task<IReadOnlyList<TournamentDetailsResponse>> GetUpcomingForUserAsync(int userId, CancellationToken cancellationToken);
}