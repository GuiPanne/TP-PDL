namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>
/// RegisteredCount : nombre d'inscrits (table participer), joueurs fictifs compris.
/// GameId / Game : jeu du tournoi (table jeu), null pour un ancien tournoi sans jeu.
/// OrganizerId : compte qui a créé le tournoi (null pour les anciens tournois).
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
    string? Game,
    bool IsPublic = true,
    int? OrganizerId = null);
