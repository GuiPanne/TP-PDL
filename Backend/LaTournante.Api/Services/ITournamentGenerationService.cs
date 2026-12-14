using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface ITournamentGenerationService
{
    Task<GeneratedTournamentResponse> StartAsync(
        int tournamentId,
        CancellationToken cancellationToken);

    Task<GeneratedTournamentResponse> GenerateBracketAsync(
        int tournamentId,
        CancellationToken cancellationToken);
}
