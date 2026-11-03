namespace LaTournante.Api.DTOs.Tournaments;

public sealed record GeneratedTournamentResponse(
    int Id,
    string Status,
    string Phase,
    IReadOnlyList<CreatedTournamentGroup> Groups,
    IReadOnlyList<CreatedTournamentBracket> Brackets);
