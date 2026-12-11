using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface IUserTournamentService
{
    /// <summary>Tournois auxquels l'utilisateur est inscrit, privés compris.</summary>
    Task<IReadOnlyList<UserTournamentResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken);

    /// <summary>Tournois créés par l'utilisateur, privés compris.</summary>
    Task<IReadOnlyList<TournamentDetailsResponse>> GetCreatedByAsync(int userId, CancellationToken cancellationToken);
}
