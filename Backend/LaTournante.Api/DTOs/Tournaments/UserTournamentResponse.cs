namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>
/// Tournoi auquel un joueur est inscrit, avec sa place (seed) et son classement final (null tant que le tournoi
/// n'est pas terminé, et pour les joueurs éliminés avant la finale).
/// </summary>
public sealed record UserTournamentResponse(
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
    bool IsPublic,
    int? OrganizerId,
    int? GameId,
    string? Game,
    int? Seed,
    int? FinalRank);
