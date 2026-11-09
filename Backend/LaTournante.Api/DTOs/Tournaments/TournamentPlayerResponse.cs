namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>Joueur inscrit à un tournoi (table participer) : jamais son e-mail ni ses informations de compte.</summary>
public sealed record TournamentPlayerResponse(int UserId, string Pseudo, int? Seed);
