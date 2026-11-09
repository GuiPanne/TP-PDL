using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface ITournamentQueryService
{
    /// <summary>Tous les tournois publics, quel que soit leur statut, du plus tôt au plus tard.</summary>
    Task<IReadOnlyList<TournamentDetailsResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<TournamentDetailsResponse?> GetPublicByIdAsync(int id, CancellationToken cancellationToken);
}
