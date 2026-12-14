namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>
/// Joueur inscrit à un tournoi (table participer) : jamais son e-mail ni ses informations de compte.
/// IsFictional : joueur ajouté pour une démonstration (compte invité, sans connexion possible).
/// </summary>
public sealed record TournamentPlayerResponse(int UserId, string Pseudo, int? Seed, bool IsFictional);
