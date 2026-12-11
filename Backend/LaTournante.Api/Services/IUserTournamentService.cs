using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface IUserTournamentService
{
    /// <summary>Tournois auxquels l'utilisateur est inscrit, privés compris.</summary>
    Task<IReadOnlyList<UserTournamentResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken);

    /// <summary>Tournois créés par l'utilisateur, privés compris.</summary>
    Task<IReadOnlyList<TournamentDetailsResponse>> GetCreatedByAsync(int userId, CancellationToken cancellationToken);

    /// <summary>Tournois auxquels le joueur est inscrit et qui n'ont pas encore été lancés, du plus proche au plus lointain.</summary>
    Task<IReadOnlyList<TournamentDetailsResponse>> GetUpcomingForUserAsync(int userId, CancellationToken cancellationToken);
}
