namespace LaTournante.Api.DTOs.Matches;

/// <summary>
/// Déroulé d'un tournoi, tel que la page du tournoi l'affiche (contrat défini côté front, services/matchService.js).
/// Matches est vide tant que le tournoi n'est pas lancé.
/// </summary>
public sealed record TournamentRunResponse(
    string Status,
    bool IsFinished,
    RunPlayerResponse? Champion,
    IReadOnlyList<RunGroupResponse> Groups,
    IReadOnlyList<RunMatchResponse> Matches);

public sealed record RunPlayerResponse(int UserId, string Pseudo, bool IsFictional);

/// <summary>Classement provisoire d'une poule : victoires, puis seed. Les premiers sont marqués qualifiés.</summary>
public sealed record RunGroupResponse(string Name, IReadOnlyList<RunStandingResponse> Standings);

public sealed record RunStandingResponse(int UserId, string Pseudo, bool IsFictional, int Played, int Wins, bool Qualified);

/// <summary>
/// Stage : « group », « winners » (Winner Bracket, finales comprises) ou « losers » (Loser Bracket).
/// IsConditional : finale décisive, jouée seulement si le champion du loser bracket gagne la première finale.
/// WinnerSlot : 1 ou 2 une fois le vainqueur désigné.
/// </summary>
public sealed record RunMatchResponse(
    int Id,
    string Stage,
    string? GroupName,
    int? Round,
    int? Position,
    bool IsConditional,
    bool IsBye,
    DateTime? PlayedAt,
    int? WinnerSlot,
    IReadOnlyList<RunMatchPlayerResponse> Players,
    MatchRouteResponse? WinnerGoesTo,
    MatchRouteResponse? LoserGoesTo);

public sealed record RunMatchPlayerResponse(int Slot, int UserId, string Pseudo, int? Score, bool IsFictional);

/// <summary>Match suivant et place (1 ou 2) où va le gagnant ou le perdant.</summary>
public sealed record MatchRouteResponse(int MatchId, int Slot);

public sealed class SetMatchResultRequest
{
    public int? WinnerUserId { get; init; }
}
