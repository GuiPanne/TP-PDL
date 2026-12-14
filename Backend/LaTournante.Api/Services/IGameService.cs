using LaTournante.Api.DTOs.Games;

namespace LaTournante.Api.Services;

public interface IGameService
{
    /// <summary>Tous les jeux proposables pour un tournoi, par ordre alphabétique.</summary>
    Task<IReadOnlyList<GameResponse>> GetAllAsync(CancellationToken cancellationToken);
}
