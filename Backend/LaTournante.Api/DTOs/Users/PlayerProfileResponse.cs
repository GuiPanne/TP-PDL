namespace LaTournante.Api.DTOs.Users;

/// <summary>Profil d'un joueur : son pseudo et son historique de tournois (jamais son email ni son mot de passe).</summary>
public sealed record PlayerProfileResponse(
    int Id,
    string Pseudo,
    bool IsFictional,
    IReadOnlyList<PlayerHistoryEntry> History);

/// <summary>
/// Un tournoi auquel le joueur est inscrit. State : « finished », « ongoing » (en cours) ou « upcoming » (à venir).
/// FinalRank : sa place finale, connue seulement une fois le tournoi terminé.
/// </summary>
public sealed record PlayerHistoryEntry(
    int TournamentId,
    string Name,
    string? Category,
    DateTime? StartsAt,
    int PlayerCount,
    int? Seed,
    int? FinalRank,
    string State);
