using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface IUserTournamentService
{
    Task<IReadOnlyList<TournamentDetailsResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken);
}
