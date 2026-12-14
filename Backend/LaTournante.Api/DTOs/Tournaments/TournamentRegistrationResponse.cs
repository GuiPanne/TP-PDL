namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>Inscription enregistrée : la place (seed) du joueur et le remplissage du tournoi.</summary>
public sealed record TournamentRegistrationResponse(
    int TournamentId,
    int UserId,
    int Seed,
    int RegisteredCount,
    int PlayerCount);
