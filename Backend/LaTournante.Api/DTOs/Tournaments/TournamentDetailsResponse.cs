namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>
/// RegisteredCount : nombre d'inscrits (table participer), joueurs fictifs compris.
/// GameId / Game : jeu du tournoi (table jeu), null pour un ancien tournoi sans jeu.
/// </summary>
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
    string Status,
    int RegisteredCount,
    int? GameId,
    string? Game);
