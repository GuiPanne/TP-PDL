namespace LaTournante.Api.DTOs.Tournaments;

public sealed record OpenTournamentResponse(
    int Id,
    string Name,
    string? Description,
    DateTime? StartsAt,
    int PlayerCount,
    DateTime? EndsAt);
