namespace LaTournante.Api.Domain;

public sealed record DrawSlot(
    string Source,
    int? Seed = null,
    int? MatchKey = null,
    int? GroupIndex = null,
    int? GroupRank = null)
{
    public static DrawSlot ForSeed(int seed) => new("seed", Seed: seed);
    public static DrawSlot ForWinner(int matchKey) => new("winner", MatchKey: matchKey);
    public static DrawSlot ForLoser(int matchKey) => new("loser", MatchKey: matchKey);

    public static DrawSlot ForGroupQualifier(int groupIndex, int rank)
    {
        return new DrawSlot("group", GroupIndex: groupIndex, GroupRank: rank);
    }
}

public sealed record DrawMatch(
    int Key,
    int Round,
    int Position,
    DrawSlot? SlotOne,
    DrawSlot? SlotTwo,
    bool IsConditional = false,
    bool IsBye = false);

public sealed record DrawGroup(
    int Index,
    string Name,
    IReadOnlyList<int> Seeds,
    IReadOnlyList<DrawMatch> Matches);

public sealed record DrawBracket(
    string Type,
    IReadOnlyList<DrawMatch> Matches);

public sealed record TournamentDraw(
    IReadOnlyList<DrawGroup> Groups,
    IReadOnlyList<DrawBracket> Brackets);
