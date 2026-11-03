using LaTournante.Api.Services;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Tests;

public sealed class TournamentDrawBuilderTests
{
    [Theory]
    [InlineData(2, 2, 0)]
    [InlineData(3, 4, 1)]
    [InlineData(5, 8, 3)]
    [InlineData(6, 8, 2)]
    [InlineData(8, 8, 0)]
    [InlineData(12, 16, 4)]
    [InlineData(16, 16, 0)]
    [InlineData(24, 32, 8)]
    [InlineData(32, 32, 0)]
    public void CalculateByes(int qualifiers, int size, int byes)
    {
        var result = TournamentBracketMath.Calculate(qualifiers);
        Assert.Equal(size, result.BracketSize);
        Assert.Equal(byes, result.ByeCount);
    }

    [Fact]
    public void SixQualifiers_SeedsOneAndTwoReceiveFirstRoundByesInOppositeHalves()
    {
        var draw = new TournamentDrawBuilder().Build(Enumerable.Range(1, 6).ToArray(), null, null, false);
        var firstRound = Assert.Single(draw.Brackets).Matches.Where(x => x.Round == 1).ToArray();
        Assert.Equal(4, firstRound.Length);
        var byes = firstRound.Where(x => x.IsBye).ToArray();
        Assert.Equal(2, byes.Length);
        Assert.Equal(new int?[] { 1, 2 }, byes.Select(x => (x.SlotOne ?? x.SlotTwo)!.Seed).Order());
        Assert.Equal(new[] { 1, 3 }, byes.Select(x => x.Position).Order());
        Assert.All(byes, x => Assert.True((x.SlotOne is null) != (x.SlotTwo is null)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EliminationGraph_EliminatesEveryPlayerExceptChampionWithoutSelfMatches(bool doubleElimination)
    {
        for (var count = 2; count <= 64; count++)
        for (var scenario = 0; scenario < 8; scenario++)
        {
            var players = Enumerable.Range(1, count).ToArray();
            var draw = new TournamentDrawBuilder().Build(players, null, null, doubleElimination);
            var matches = draw.Brackets.SelectMany(bracket => bracket.Matches).OrderBy(match => match.Key).ToArray();
            var info = TournamentBracketMath.Calculate(count);
            Assert.Equal((doubleElimination ? 2 * count - 1 : count - 1) + info.ByeCount, matches.Length);
            var results = new Dictionary<int, (int Winner, int? Loser)>();
            var losses = players.ToDictionary(id => id, _ => 0);
            var random = new Random(count * 8 + scenario);
            var maxLosses = doubleElimination ? 2 : 1;
            foreach (var match in matches)
            {
                int Player(DrawSlot slot) => slot.Source switch
                {
                    "seed" => slot.Seed!.Value,
                    "winner" => results[slot.MatchKey!.Value].Winner,
                    "loser" => results[slot.MatchKey!.Value].Loser!.Value,
                    _ => throw new InvalidOperationException()
                };
                if (match.IsBye)
                {
                    results.Add(match.Key, (Player((match.SlotOne ?? match.SlotTwo)!), null));
                    continue;
                }
                var one = Player(match.SlotOne!);
                var two = Player(match.SlotTwo!);
                Assert.NotEqual(one, two);
                if (match.IsConditional && (losses[one] == maxLosses || losses[two] == maxLosses)) continue;
                Assert.True(losses[one] < maxLosses && losses[two] < maxLosses);
                var winner = random.Next(2) == 0 ? one : two;
                var loser = winner == one ? two : one;
                losses[loser]++;
                results.Add(match.Key, (winner, loser));
            }
            Assert.Single(losses, pair => pair.Value < maxLosses);
            Assert.Equal(count - 1, losses.Count(pair => pair.Value == maxLosses));
        }
    }

    [Fact]
    public void Groups_AreBalancedAndEachPairPlaysOnceWithoutDoubleBooking()
    {
        var draw = new TournamentDrawBuilder().Build(Enumerable.Range(1, 17).ToArray(), 3, 2, true);
        Assert.Equal(new[] { "Poule A", "Poule B", "Poule C" }, draw.Groups.Select(group => group.Name));
        Assert.Equal(17, draw.Groups.SelectMany(group => group.Seeds).Distinct().Count());
        Assert.True(draw.Groups.Max(group => group.Seeds.Count) - draw.Groups.Min(group => group.Seeds.Count) <= 1);
        foreach (var group in draw.Groups)
        {
            var size = group.Seeds.Count;
            Assert.Equal(size * (size - 1) / 2, group.Matches.Count);
            Assert.Equal(group.Matches.Count, group.Matches.Select(match =>
                string.Join(",", new[] { match.SlotOne!.Seed, match.SlotTwo!.Seed }.Order())).Distinct().Count());
            foreach (var round in group.Matches.GroupBy(match => match.Round))
            {
                var players = round.SelectMany(match => new[] { match.SlotOne!.Seed, match.SlotTwo!.Seed }).ToArray();
                Assert.Equal(players.Length, players.Distinct().Count());
            }
        }
        var qualifierSlots = draw.Brackets.SelectMany(bracket => bracket.Matches)
            .SelectMany(match => new[] { match.SlotOne, match.SlotTwo }).OfType<DrawSlot>().Where(slot => slot.Source == "group").ToArray();
        Assert.Equal(6, qualifierSlots.Length);
        Assert.Equal(6, qualifierSlots.Select(slot => (slot.GroupIndex, slot.GroupRank)).Distinct().Count());
    }
}
