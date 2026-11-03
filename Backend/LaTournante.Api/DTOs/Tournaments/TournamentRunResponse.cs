namespace LaTournante.Api.DTOs.Tournaments;

public sealed record TournamentRunResponse(
    string Status,
    bool IsFinished,
    TournamentChampionResponse? Champion,
    IReadOnlyList<TournamentGroupStandingResponse> Groups,
    IReadOnlyList<TournamentRunMatchResponse> Matches);

public sealed record TournamentChampionResponse(int UserId, string Pseudo);

public sealed record TournamentGroupStandingResponse(
    string Name,
    IReadOnlyList<TournamentStandingResponse> Standings);

public sealed record TournamentStandingResponse(
    int UserId,
    string Pseudo,
    int Played,
    int Wins,
    bool Qualified);

public sealed record TournamentRunMatchResponse(
    int Id,
    string Stage,
    string? GroupName,
    int? Round,
    int? Position,
    DateTime? PlayedAt,
    int? WinnerSlot,
    IReadOnlyList<TournamentRunPlayerResponse> Players,
    TournamentMatchDestination? WinnerGoesTo,
    TournamentMatchDestination? LoserGoesTo);

public sealed record TournamentRunPlayerResponse(
    int Slot,
    int UserId,
    string Pseudo,
    int? Score);

public sealed record TournamentMatchDestination(int MatchId, int Slot);
