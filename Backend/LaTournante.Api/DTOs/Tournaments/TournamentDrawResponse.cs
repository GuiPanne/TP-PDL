namespace LaTournante.Api.DTOs.Tournaments;

public sealed record CreatedTournamentPlayer(
    int Id,
    string? Pseudo,
    int Seed);

public sealed record CreatedTournamentSeed(
    int Seed,
    int? PlayerId,
    int? GroupId);

public sealed record CreatedTournamentGroup(
    int Id,
    string Name,
    int QualifiedPlayerCount,
    IReadOnlyList<int> PlayerIds,
    IReadOnlyList<int> Seeds,
    IReadOnlyList<CreatedTournamentMatch> Matches);

public sealed record CreatedTournamentBracket(
    int Id,
    string Type,
    IReadOnlyList<CreatedTournamentMatch> Matches);

public sealed record CreatedTournamentMatch(
    int Id,
    int Round,
    int Position,
    bool IsConditional,
    CreatedMatchSlot? SlotOne,
    CreatedMatchSlot? SlotTwo,
    bool IsBye = false,
    bool IsResolved = false);

public sealed record CreatedMatchSlot(
    string Source,
    int? PlayerId = null,
    int? MatchId = null,
    int? GroupId = null,
    int? GroupRank = null,
    int? Seed = null);
