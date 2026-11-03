using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface ITournamentRunService
{
    Task<TournamentRunResponse> GetAsync(int tournamentId, CancellationToken cancellationToken);
}
