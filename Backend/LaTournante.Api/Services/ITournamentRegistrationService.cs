using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface ITournamentRegistrationService
{
    /// <summary>
    /// Inscrit l'utilisateur au tournoi avec le seed suivant. Lève une TournamentException :
    /// 404 si le tournoi ou le compte n'existe pas, 409 si l'inscription est impossible
    /// (inscriptions closes, tournoi commencé ou complet, joueur déjà inscrit).
    /// </summary>
    Task<TournamentRegistrationResponse> JoinAsync(int tournamentId, int userId, CancellationToken cancellationToken);

    /// <summary>
    /// Désinscrit l'utilisateur tant que les inscriptions sont ouvertes ; les seeds suivants sont renumérotés.
    /// 404 si le tournoi n'existe pas ou si l'utilisateur n'y est pas inscrit, 409 si les inscriptions sont closes.
    /// </summary>
    Task LeaveAsync(int tournamentId, int userId, CancellationToken cancellationToken);
}
