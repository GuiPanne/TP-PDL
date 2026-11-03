using LaTournante.Api.Services;

namespace LaTournante.Tests;

public sealed class TournamentDrawBuilderTests
{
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
            Assert.Equal(doubleElimination ? 2 * count - 1 : count - 1, matches.Length);
            var results = new Dictionary<int, (int Winner, int Loser)>();
            var losses = players.ToDictionary(id => id, _ => 0);
            var random = new Random(count * 8 + scenario);
            var maxLosses = doubleElimination ? 2 : 1;
            foreach (var match in matches)
            {
                int Player(DrawSlot slot) => slot.Source switch
                {
                    "player" => slot.PlayerId!.Value,
                    "winner" => results[slot.MatchKey!.Value].Winner,
                    "loser" => results[slot.MatchKey!.Value].Loser,
                    _ => throw new InvalidOperationException()
                };
                var one = Player(match.SlotOne);
                var two = Player(match.SlotTwo);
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
        Assert.Equal(17, draw.Groups.SelectMany(group => group.PlayerIds).Distinct().Count());
        Assert.True(draw.Groups.Max(group => group.PlayerIds.Count) - draw.Groups.Min(group => group.PlayerIds.Count) <= 1);
        foreach (var group in draw.Groups)
        {
            var size = group.PlayerIds.Count;
            Assert.Equal(size * (size - 1) / 2, group.Matches.Count);
            Assert.Equal(group.Matches.Count, group.Matches.Select(match =>
                string.Join(",", new[] { match.SlotOne.PlayerId, match.SlotTwo.PlayerId }.Order())).Distinct().Count());
            foreach (var round in group.Matches.GroupBy(match => match.Round))
            {
                var players = round.SelectMany(match => new[] { match.SlotOne.PlayerId, match.SlotTwo.PlayerId }).ToArray();
                Assert.Equal(players.Length, players.Distinct().Count());
            }
        }
        var qualifierSlots = draw.Brackets.SelectMany(bracket => bracket.Matches)
            .SelectMany(match => new[] { match.SlotOne, match.SlotTwo }).Where(slot => slot.Source == "group").ToArray();
        Assert.Equal(6, qualifierSlots.Length);
        Assert.Equal(6, qualifierSlots.Select(slot => (slot.GroupIndex, slot.GroupRank)).Distinct().Count());
    }
}
