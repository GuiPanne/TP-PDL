using LaTournante.Api.DTOs.Users;

namespace LaTournante.Api.Services;

public interface IUserProfileService
{
    /// <summary>
    /// Profil et historique d'un joueur, ou null s'il n'existe pas. Les autres joueurs ne voient que ses tournois
    /// publics terminés ; le joueur lui-même (`requesterId`) voit aussi ses tournois à venir, en cours et privés.
    /// </summary>
    Task<PlayerProfileResponse?> GetProfileAsync(int userId, int requesterId, CancellationToken cancellationToken);
}
