using LaTournante.Api.Domain;
using LaTournante.Api.DTOs.Matches;

namespace LaTournante.Api.Services;

public interface IMatchService
{
    /// <summary>Poules, classements et matchs d'un tournoi visible par ce compte ; null sinon.</summary>
    Task<TournamentRunResponse?> GetRunAsync(int tournamentId, TournamentViewer viewer, CancellationToken cancellationToken);

    /// <summary>
    /// Désigne le vainqueur d'un match prêt, puis fait avancer le gagnant et le perdant vers leurs matchs suivants.
    /// Le dernier match termine le tournoi. Lève une TournamentException (400, 404, 409).
    /// </summary>
    Task SetWinnerAsync(int matchId, int? winnerUserId, CancellationToken cancellationToken);
}
