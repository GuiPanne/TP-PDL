using LaTournante.Api.Domain;

namespace LaTournante.Api.Services;

public sealed class TournamentDrawBuilder
{
    public TournamentDraw Build(
        IReadOnlyList<int> seeds,
        int? groupCount,
        int? qualifiersPerGroup,
        bool hasLosersBracket,
        bool includeBrackets = true)
    {
        var nextMatchKey = 0;
        var groups = new List<DrawGroup>();

        if (groupCount.HasValue)
        {
            groups = CreateGroups(seeds, groupCount.Value, ref nextMatchKey);
        }

        if (!includeBrackets)
        {
            return new TournamentDraw(groups, []);
        }

        var entrants = CreateEliminationEntrants(seeds, groups, qualifiersPerGroup);
        var elimination = new EliminationDrawBuilder(nextMatchKey);
        var brackets = elimination.Build(entrants, hasLosersBracket);

        return new TournamentDraw(groups, brackets);
    }

    private static List<DrawGroup> CreateGroups(
        IReadOnlyList<int> seeds,
        int groupCount,
        ref int nextMatchKey)
    {
        var playersByGroup = DistributeSeeds(seeds, groupCount);
        var groups = new List<DrawGroup>();

        for (var groupIndex = 0; groupIndex < groupCount; groupIndex++)
        {
            var groupSeeds = playersByGroup[groupIndex];
            var matches = CreateRoundRobinMatches(groupSeeds, ref nextMatchKey);

            groups.Add(new DrawGroup(
                Index: groupIndex,
                Name: GroupName(groupIndex),
                Seeds: groupSeeds,
                Matches: matches));
        }

        return groups;
    }

    private static List<int>[] DistributeSeeds(IReadOnlyList<int> seeds, int groupCount)
    {
        var groups = Enumerable.Range(0, groupCount).Select(_ => new List<int>()).ToArray();

        for (var index = 0; index < seeds.Count; index++)
        {
            var distributionRow = index / groupCount;
            var positionInRow = index % groupCount;

            // Répartition en serpentin : A B C, puis C B A, etc.
            var groupIndex = distributionRow % 2 == 0
                ? positionInRow
                : groupCount - 1 - positionInRow;

            groups[groupIndex].Add(seeds[index]);
        }

        return groups;
    }

    private static List<DrawMatch> CreateRoundRobinMatches(
        IReadOnlyList<int> seeds,
        ref int nextMatchKey)
    {
        var rotation = seeds.Select(seed => (int?)seed).ToList();
        var matches = new List<DrawMatch>();

        if (rotation.Count % 2 != 0)
        {
            rotation.Add(null);
        }

        for (var round = 1; round < rotation.Count; round++)
        {
            for (var position = 0; position < rotation.Count / 2; position++)
            {
                var firstSeed = rotation[position];
                var secondSeed = rotation[rotation.Count - 1 - position];

                if (!firstSeed.HasValue || !secondSeed.HasValue)
                {
                    continue;
                }

                matches.Add(new DrawMatch(
                    Key: ++nextMatchKey,
                    Round: round,
                    Position: position + 1,
                    SlotOne: DrawSlot.ForSeed(firstSeed.Value),
                    SlotTwo: DrawSlot.ForSeed(secondSeed.Value)));
            }

            // Le premier joueur reste fixe, les autres tournent d'une place.
            var lastSeed = rotation[^1];
            rotation.RemoveAt(rotation.Count - 1);
            rotation.Insert(1, lastSeed);
        }

        return matches;
    }

    private static List<DrawSlot> CreateEliminationEntrants(
        IReadOnlyList<int> seeds,
        IReadOnlyList<DrawGroup> groups,
        int? qualifiersPerGroup)
    {
        if (groups.Count == 0)
        {
            return seeds.Select(DrawSlot.ForSeed).ToList();
        }

        var qualifiedCount = qualifiersPerGroup
            ?? throw new InvalidOperationException("Le nombre de qualifiés par poule est nécessaire.");

        var entrants = new List<DrawSlot>();

        for (var rank = 1; rank <= qualifiedCount; rank++)
        {
            foreach (var group in groups)
            {
                entrants.Add(DrawSlot.ForGroupQualifier(group.Index, rank));
            }
        }

        return entrants;
    }

    public static string GroupName(int index)
    {
        var letters = string.Empty;

        // Après Poule Z : Poule AA, Poule AB...
        for (var number = index + 1; number > 0; number = (number - 1) / 26)
        {
            letters = (char)('A' + (number - 1) % 26) + letters;
        }

        return $"Poule {letters}";
    }
}
