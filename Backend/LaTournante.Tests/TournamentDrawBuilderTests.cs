using LaTournante.Api.Domain;
using LaTournante.Api.Services;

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
        var bracket = Assert.Single(draw.Brackets);
        var firstRound = bracket.Matches.Where(match => match.Round == 1).ToArray();
        var byes = firstRound.Where(match => match.IsBye).ToArray();

        Assert.Equal(4, firstRound.Length);
        Assert.Equal(2, byes.Length);
        Assert.Equal(new int?[] { 1, 2 }, byes.Select(match => (match.SlotOne ?? match.SlotTwo)!.Seed).Order());
        Assert.Equal(new[] { 1, 3 }, byes.Select(match => match.Position).Order());
        Assert.All(byes, match => Assert.True((match.SlotOne is null) != (match.SlotTwo is null)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EliminationGraph_EliminatesEveryPlayerExceptChampionWithoutSelfMatches(bool doubleElimination)
    {
        for (var playerCount = 2; playerCount <= 64; playerCount++)
        {
            for (var scenario = 0; scenario < 8; scenario++)
            {
                SimulateTournament(playerCount, scenario, doubleElimination);
            }
        }
    }

    private static void SimulateTournament(int playerCount, int scenario, bool doubleElimination)
    {
        var players = Enumerable.Range(1, playerCount).ToArray();
        var draw = new TournamentDrawBuilder().Build(players, null, null, doubleElimination);
        var matches = draw.Brackets.SelectMany(bracket => bracket.Matches).OrderBy(match => match.Key).ToArray();

        var info = TournamentBracketMath.Calculate(playerCount);
        var playedMatches = doubleElimination ? 2 * playerCount - 1 : playerCount - 1;
        Assert.Equal(playedMatches + info.ByeCount, matches.Length);

        var results = new Dictionary<int, (int Winner, int? Loser)>();
        var losses = players.ToDictionary(playerId => playerId, _ => 0);
        var random = new Random(playerCount * 8 + scenario);
        var eliminationThreshold = doubleElimination ? 2 : 1;

        foreach (var match in matches)
        {
            if (match.IsBye)
            {
                var player = ResolvePlayer((match.SlotOne ?? match.SlotTwo)!, results);
                results.Add(match.Key, (player, null));
                continue;
            }

            var firstPlayer = ResolvePlayer(match.SlotOne!, results);
            var secondPlayer = ResolvePlayer(match.SlotTwo!, results);
            Assert.NotEqual(firstPlayer, secondPlayer);

            var playerAlreadyEliminated = losses[firstPlayer] == eliminationThreshold ||
                                          losses[secondPlayer] == eliminationThreshold;

            if (match.IsConditional && playerAlreadyEliminated)
            {
                continue;
            }

            Assert.True(losses[firstPlayer] < eliminationThreshold && losses[secondPlayer] < eliminationThreshold);

            var winner = random.Next(2) == 0 ? firstPlayer : secondPlayer;
            var loser = winner == firstPlayer ? secondPlayer : firstPlayer;

            losses[loser]++;
            results.Add(match.Key, (winner, loser));
        }

        Assert.Single(losses, player => player.Value < eliminationThreshold);
        Assert.Equal(playerCount - 1, losses.Count(player => player.Value == eliminationThreshold));
    }

    private static int ResolvePlayer(
        DrawSlot slot,
        IReadOnlyDictionary<int, (int Winner, int? Loser)> results)
    {
        return slot.Source switch
        {
            "seed" => slot.Seed!.Value,
            "winner" => results[slot.MatchKey!.Value].Winner,
            "loser" => results[slot.MatchKey!.Value].Loser!.Value,
            _ => throw new InvalidOperationException($"Source de joueur inconnue : {slot.Source}.")
        };
    }

    [Fact]
    public void Groups_AreBalancedAndEachPairPlaysOnceWithoutDoubleBooking()
    {
        var draw = new TournamentDrawBuilder().Build(Enumerable.Range(1, 17).ToArray(), 3, 2, true);

        Assert.Equal(new[] { "Poule A", "Poule B", "Poule C" }, draw.Groups.Select(group => group.Name));
        Assert.Equal(17, draw.Groups.SelectMany(group => group.Seeds).Distinct().Count());

        var smallestGroup = draw.Groups.Min(group => group.Seeds.Count);
        var largestGroup = draw.Groups.Max(group => group.Seeds.Count);
        Assert.True(largestGroup - smallestGroup <= 1);

        foreach (var group in draw.Groups)
        {
            var playerCount = group.Seeds.Count;
            Assert.Equal(playerCount * (playerCount - 1) / 2, group.Matches.Count);

            var opponentPairs = group.Matches.Select(match =>
                string.Join(",", new[] { match.SlotOne!.Seed, match.SlotTwo!.Seed }.Order()));

            Assert.Equal(group.Matches.Count, opponentPairs.Distinct().Count());

            foreach (var round in group.Matches.GroupBy(match => match.Round))
            {
                var players = round
                    .SelectMany(match => new[] { match.SlotOne!.Seed, match.SlotTwo!.Seed })
                    .ToArray();

                Assert.Equal(players.Length, players.Distinct().Count());
            }
        }

        var qualifierSlots = draw.Brackets
            .SelectMany(bracket => bracket.Matches)
            .SelectMany(match => new[] { match.SlotOne, match.SlotTwo })
            .OfType<DrawSlot>()
            .Where(slot => slot.Source == "group")
            .ToArray();

        Assert.Equal(6, qualifierSlots.Length);
        Assert.Equal(6, qualifierSlots.Select(slot => (slot.GroupIndex, slot.GroupRank)).Distinct().Count());
    }
}
