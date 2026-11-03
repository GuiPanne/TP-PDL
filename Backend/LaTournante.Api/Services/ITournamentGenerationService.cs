using LaTournante.Api.DTOs.Tournaments;
using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Services;

public interface ITournamentGenerationService
{
    Task<GeneratedTournamentResponse> StartAsync(
        int tournamentId,
        CancellationToken cancellationToken);

    Task<GeneratedTournamentResponse> GenerateBracketAsync(
        int tournamentId,
        CancellationToken cancellationToken);

    // Prépare l'arbre dans la transaction de l'appelant, notamment lors du dernier résultat de poule.
    void GenerateQualifiedBracket(Tournament tournament);
}
