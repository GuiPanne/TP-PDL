using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

public interface ITournamentCreationService
{
    Task<CreatedTournamentResponse> CreateAsync(
        CreateTournamentRequest request,
        int organizerId,
        CancellationToken cancellationToken);
}
