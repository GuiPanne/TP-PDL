namespace LaTournante.Api.Services;

public sealed record DrawSlot(string Source, int? Seed = null, int? MatchKey = null, int? GroupIndex = null, int? GroupRank = null);
public sealed record DrawMatch(int Key, int Round, int Position, DrawSlot? SlotOne, DrawSlot? SlotTwo, bool IsConditional = false, bool IsBye = false);
public sealed record DrawGroup(int Index, string Name, IReadOnlyList<int> Seeds, IReadOnlyList<DrawMatch> Matches);
public sealed record DrawBracket(string Type, IReadOnlyList<DrawMatch> Matches);
public sealed record TournamentDraw(IReadOnlyList<DrawGroup> Groups, IReadOnlyList<DrawBracket> Brackets);

/// <summary>Conserve les byes du premier tour principal et saute les combats vides du loser bracket.</summary>
public sealed class TournamentDrawBuilder
{
    public TournamentDraw Build(IReadOnlyList<int> seeds, int? groupCount, int? qualifiersPerGroup, bool hasLosersBracket, bool includeBrackets = true)
    {
        var key = 0;
        var groups = new List<DrawGroup>();
        var entrants = new List<DrawSlot>();
        if (groupCount is int count)
        {
            var playersByGroup = Enumerable.Range(0, count).Select(_ => new List<int>()).ToArray();
            for (var i = 0; i < seeds.Count; i++)
            {
                var index = i / count % 2 == 0 ? i % count : count - 1 - i % count;
                playersByGroup[index].Add(seeds[i]);
            }
            for (var i = 0; i < count; i++)
            {
                var matches = new List<DrawMatch>();
                var rotation = playersByGroup[i].Select(id => (int?)id).ToList();
                if (rotation.Count % 2 != 0) rotation.Add(null);
                for (var round = 1; round < rotation.Count; round++)
                {
                    for (var position = 0; position < rotation.Count / 2; position++)
                    {
                        var first = rotation[position];
                        var second = rotation[rotation.Count - 1 - position];
                        if (first.HasValue && second.HasValue)
                            matches.Add(new(++key, round, position + 1, new("seed", first), new("seed", second)));
                    }
                    var last = rotation[^1];
                    rotation.RemoveAt(rotation.Count - 1);
                    rotation.Insert(1, last);
                }
                groups.Add(new(i, GroupName(i), playersByGroup[i], matches));
            }
            for (var rank = 1; rank <= qualifiersPerGroup!.Value; rank++)
                for (var i = 0; i < count; i++)
                    entrants.Add(new("group", GroupIndex: i, GroupRank: rank));
        }
        else
        {
            entrants.AddRange(seeds.Select(id => new DrawSlot("seed", Seed: id)));
        }

        if (!includeBrackets) return new(groups, []);
        var winners = new List<DrawMatch>();
        var losers = new List<DrawMatch>();
        (DrawSlot? Winner, DrawSlot? Loser) AddMatch(List<DrawMatch> target, DrawSlot? one, DrawSlot? two, int round, int position, bool conditional = false, bool keepBye = false)
        {
            if (one is null && two is null) return (null, null);
            var bye = one is null || two is null;
            if (bye && !keepBye) return (one ?? two, null);
            var match = new DrawMatch(++key, round, position, one, two, conditional, bye);
            target.Add(match);
            return (new("winner", MatchKey: key), bye ? null : new("loser", MatchKey: key));
        }

        var size = 2;
        while (size < entrants.Count) size *= 2;
        var seedOrder = new List<int> { 0, 1 };
        while (seedOrder.Count < size)
        {
            var nextSize = seedOrder.Count * 2;
            seedOrder = seedOrder.SelectMany(seed => new[] { seed, nextSize - 1 - seed }).ToList();
        }
        var active = seedOrder.Select(seed => seed < entrants.Count ? entrants[seed] : null).ToList();
        var losersByWinnerRound = new List<List<DrawSlot?>>();
        var winnerRound = 1;
        while (active.Count > 1)
        {
            var next = new List<DrawSlot?>();
            var dropped = new List<DrawSlot?>();
            for (var i = 0; i < active.Count; i += 2)
            {
                var result = AddMatch(winners, active[i], active[i + 1], winnerRound, i / 2 + 1, keepBye: winnerRound == 1);
                next.Add(result.Winner);
                dropped.Add(result.Loser);
            }
            active = next;
            losersByWinnerRound.Add(dropped);
            winnerRound++;
        }

        var brackets = new List<DrawBracket> { new("Winner Bracket", winners) };
        if (hasLosersBracket)
        {
            var lower = losersByWinnerRound[0];
            var lowerRound = 1;
            if (lower.Count > 1)
            {
                var next = new List<DrawSlot?>();
                for (var i = 0; i < lower.Count; i += 2)
                    next.Add(AddMatch(losers, lower[i], lower[i + 1], lowerRound, i / 2 + 1).Winner);
                lower = next;
                lowerRound++;
            }
            for (var r = 1; r < losersByWinnerRound.Count; r++)
            {
                var dropped = losersByWinnerRound[r];
                var next = new List<DrawSlot?>();
                for (var i = 0; i < lower.Count; i++)
                    next.Add(AddMatch(losers, lower[i], dropped[dropped.Count - 1 - i], lowerRound, i + 1).Winner);
                lower = next;
                lowerRound++;
                if (lower.Count > 1)
                {
                    next = [];
                    for (var i = 0; i < lower.Count; i += 2)
                        next.Add(AddMatch(losers, lower[i], lower[i + 1], lowerRound, i / 2 + 1).Winner);
                    lower = next;
                    lowerRound++;
                }
            }
            var final = AddMatch(winners, active.Single(), lower.Single(), winnerRound, 1);
            AddMatch(winners, final.Winner, final.Loser, winnerRound + 1, 1, conditional: true);
            brackets.Add(new("Loser Bracket", losers));
        }
        return new(groups, brackets);
    }

    public static string GroupName(int index)
    {
        var name = string.Empty;
        for (var value = index + 1; value > 0; value = (value - 1) / 26)
            name = (char)('A' + (value - 1) % 26) + name;
        return $"Poule {name}";
    }
}
