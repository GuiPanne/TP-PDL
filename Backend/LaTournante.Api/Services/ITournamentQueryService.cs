using LaTournante.Api.Domain;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface ITournamentQueryService
{
    /// <summary>Tous les tournois publics, quel que soit leur statut, du plus tôt au plus tard.</summary>
    Task<IReadOnlyList<TournamentDetailsResponse>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Un tournoi visible par ce compte ; null s'il n'existe pas ou est privé et invisible pour lui.</summary>
    Task<TournamentDetailsResponse?> GetByIdAsync(int id, TournamentViewer viewer, CancellationToken cancellationToken);

    /// <summary>Inscrits d'un tournoi visible par ce compte, par seed croissant ; null sinon.</summary>
    Task<IReadOnlyList<TournamentPlayerResponse>?> GetPlayersAsync(int id, TournamentViewer viewer, CancellationToken cancellationToken);
}
