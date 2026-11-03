namespace LaTournante.Api.DTOs.Tournaments;

public sealed record CreatedTournamentResponse(
    int Id, string Name, string? Description, DateTime? StartsAt, DateTime? EndsAt,
    DateTime? RegistrationClosesAt, string? Category, string? Game, string? Location,
    string Status, int PlayerCount, bool HasGroups, bool HasLosersBracket, bool IsPublic,
    IReadOnlyList<CreatedTournamentPlayer> Players,
    IReadOnlyList<CreatedTournamentSeed> Seeds,
    IReadOnlyList<CreatedTournamentGroup> Groups,
    IReadOnlyList<CreatedTournamentBracket> Brackets)
{
    public int? GroupCount => HasGroups ? Groups.Count : null;
    public int? QualifiedPerGroup => HasGroups ? Groups.First().QualifiedPlayerCount : null;
    public int QualifierCount => HasGroups ? Groups.Sum(group => group.QualifiedPlayerCount) : PlayerCount;
    public int BracketSize => TournamentBracketMath.Calculate(QualifierCount).BracketSize;
    public int ByeCount => BracketSize - QualifierCount;
    public IReadOnlyList<string> BracketTypes => Brackets.Select(bracket => bracket.Type).ToArray();
    public string StatusLabel => Status;
    public bool IsFinished => false;
}

public sealed record CreatedTournamentPlayer(int Id, string? Pseudo, int Seed);
public sealed record CreatedTournamentSeed(int Seed, int? PlayerId, int? GroupId);
public sealed record CreatedTournamentGroup(
    int Id, string Name, int QualifiedPlayerCount, IReadOnlyList<int> PlayerIds,
    IReadOnlyList<int> Seeds,
    IReadOnlyList<CreatedTournamentMatch> Matches);
public sealed record CreatedTournamentBracket(int Id, string Type, IReadOnlyList<CreatedTournamentMatch> Matches);
public sealed record CreatedTournamentMatch(
    int Id, int Round, int Position, bool IsConditional, CreatedMatchSlot? SlotOne, CreatedMatchSlot? SlotTwo,
    bool IsBye = false, bool IsResolved = false);
public sealed record CreatedMatchSlot(
    string Source, int? PlayerId = null, int? MatchId = null, int? GroupId = null, int? GroupRank = null, int? Seed = null);

public sealed record GeneratedTournamentResponse(int Id, string Status, string Phase,
    IReadOnlyList<CreatedTournamentGroup> Groups, IReadOnlyList<CreatedTournamentBracket> Brackets);

public sealed record TournamentBracketInfo(int QualifierCount, int BracketSize, int ByeCount);
public static class TournamentBracketMath
{
    public static TournamentBracketInfo Calculate(int qualifiers)
    {
        if (qualifiers is < 2 or > 512) throw new ArgumentOutOfRangeException(nameof(qualifiers));
        var size = 2;
        while (size < qualifiers) size *= 2;
        return new(qualifiers, size, size - qualifiers);
    }
}
