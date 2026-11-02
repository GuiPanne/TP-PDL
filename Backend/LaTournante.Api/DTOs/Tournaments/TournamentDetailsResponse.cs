namespace LaTournante.Api.DTOs.Tournaments;

public sealed record TournamentDetailsResponse(
    int Id,
    string Name,
    string? Description,
    DateTime? StartsAt,
    bool IsFinished,
    int PlayerCount,
    bool HasGroups,
    bool HasLosersBracket,
    DateTime? EndsAt,
    string Status);
