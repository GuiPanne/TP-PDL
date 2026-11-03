namespace LaTournante.Api.DTOs.Tournaments;

public sealed record CreatedTournamentResponse(
    int Id, string Name, string? Description, DateTime? StartsAt, DateTime? EndsAt,
    DateTime? RegistrationClosesAt, string? Category, string? Game, string? Location,
    string Status, int PlayerCount, bool HasGroups, bool HasLosersBracket, bool IsPublic,
    IReadOnlyList<CreatedTournamentPlayer> Players,
    IReadOnlyList<CreatedTournamentSeed> Seeds,
    IReadOnlyList<CreatedTournamentGroup> Groups,
    IReadOnlyList<CreatedTournamentBracket> Brackets);

public sealed record CreatedTournamentPlayer(int Id, string? Pseudo, int Seed);
public sealed record CreatedTournamentSeed(int Seed, int? PlayerId, int? GroupId);
public sealed record CreatedTournamentGroup(
    int Id, string Name, int QualifiedPlayerCount, IReadOnlyList<int> PlayerIds,
    IReadOnlyList<int> Seeds,
    IReadOnlyList<CreatedTournamentMatch> Matches);
public sealed record CreatedTournamentBracket(int Id, string Type, IReadOnlyList<CreatedTournamentMatch> Matches);
public sealed record CreatedTournamentMatch(
    int Id, int Round, int Position, bool IsConditional, CreatedMatchSlot SlotOne, CreatedMatchSlot SlotTwo);
public sealed record CreatedMatchSlot(
    string Source, int? PlayerId = null, int? MatchId = null, int? GroupId = null, int? GroupRank = null, int? Seed = null);
