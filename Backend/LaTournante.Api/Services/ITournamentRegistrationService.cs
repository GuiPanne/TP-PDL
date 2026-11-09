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
}
