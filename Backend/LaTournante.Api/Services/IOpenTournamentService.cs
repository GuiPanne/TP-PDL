using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface IOpenTournamentService
{
    Task<IReadOnlyList<OpenTournamentResponse>> GetOpenAsync(CancellationToken cancellationToken);
    Task<TournamentDetailsResponse?> GetPublicByIdAsync(int id, CancellationToken cancellationToken);
}
