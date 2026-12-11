using LaTournante.Api.Domain;

namespace LaTournante.Api.Services;

// Une instance est créée pour chaque tirage : les clés et les listes ne sont jamais partagées entre requêtes.
internal sealed class EliminationDrawBuilder(int firstMatchKey)
{
    private int _nextMatchKey = firstMatchKey;
    private readonly List<DrawMatch> _winnerMatches = [];
    private readonly List<DrawMatch> _loserMatches = [];

    public IReadOnlyList<DrawBracket> Build(IReadOnlyList<DrawSlot> entrants, bool hasLosersBracket)
    {
        var initialSlots = PlaceSeeds(entrants);
        var winnerBracket = BuildWinnerRounds(initialSlots);

        if (hasLosersBracket)
        {
            var loserChampion = BuildLoserRounds(winnerBracket.LosersByRound);
            AddGrandFinals(winnerBracket.Champion, loserChampion, winnerBracket.NextRound);
        }

        var brackets = new List<DrawBracket>
        {
            new("Winner Bracket", _winnerMatches)
        };

        if (hasLosersBracket)
        {
            brackets.Add(new DrawBracket("Loser Bracket", _loserMatches));
        }

        return brackets;
    }

    private static List<DrawSlot?> PlaceSeeds(IReadOnlyList<DrawSlot> entrants)
    {
        var bracketSize = TournamentBracketMath.Calculate(entrants.Count).BracketSize;

        return SeedOrder(bracketSize)
            .Select(seed => seed < entrants.Count ? entrants[seed] : null)
            .ToList();
    }

    /// <summary>
    /// Adversaire de chaque tête de série au premier tour, en index de 0 à entrantCount - 1.
    /// Une tête de série exemptée (bye) n'a pas d'adversaire et n'apparaît pas.
    /// </summary>
    public static Dictionary<int, int> FirstRoundOpponents(int entrantCount)
    {
        var bracketSize = TournamentBracketMath.Calculate(entrantCount).BracketSize;
        var order = SeedOrder(bracketSize);
        var opponents = new Dictionary<int, int>();

        for (var index = 0; index + 1 < order.Count; index += 2)
        {
            var (first, second) = (order[index], order[index + 1]);

            if (first < entrantCount && second < entrantCount)
            {
                opponents[first] = second;
                opponents[second] = first;
            }
        }

        return opponents;
    }

    private static List<int> SeedOrder(int bracketSize)
    {
        var seedOrder = new List<int> { 0, 1 };

        while (seedOrder.Count < bracketSize)
        {
            var nextSize = seedOrder.Count * 2;
            var expandedOrder = new List<int>();

            foreach (var seed in seedOrder)
            {
                expandedOrder.Add(seed);
                expandedOrder.Add(nextSize - 1 - seed);
            }

            seedOrder = expandedOrder;
        }

        return seedOrder;
    }

    private WinnerBracketResult BuildWinnerRounds(List<DrawSlot?> initialSlots)
    {
        var remainingPlayers = initialSlots;
        var losersByRound = new List<List<DrawSlot?>>();
        var round = 1;

        while (remainingPlayers.Count > 1)
        {
            var result = PlayRound(
                remainingPlayers,
                _winnerMatches,
                round,
                preserveByes: round == 1);

            remainingPlayers = result.Winners;
            losersByRound.Add(result.Losers);
            round++;
        }

        return new WinnerBracketResult(remainingPlayers.Single(), losersByRound, round);
    }

    private DrawSlot? BuildLoserRounds(IReadOnlyList<List<DrawSlot?>> losersByWinnerRound)
    {
        var remainingPlayers = losersByWinnerRound[0];
        var round = 1;

        if (remainingPlayers.Count > 1)
        {
            remainingPlayers = PlayRound(remainingPlayers, _loserMatches, round++).Winners;
        }

        for (var winnerRound = 1; winnerRound < losersByWinnerRound.Count; winnerRound++)
        {
            var incomingLosers = losersByWinnerRound[winnerRound];
            remainingPlayers = PlayLoserDropRound(remainingPlayers, incomingLosers, round++);

            if (remainingPlayers.Count > 1)
            {
                remainingPlayers = PlayRound(remainingPlayers, _loserMatches, round++).Winners;
            }
        }

        return remainingPlayers.Single();
    }

    private List<DrawSlot?> PlayLoserDropRound(
        IReadOnlyList<DrawSlot?> remainingPlayers,
        IReadOnlyList<DrawSlot?> incomingLosers,
        int round)
    {
        var winners = new List<DrawSlot?>();

        for (var index = 0; index < remainingPlayers.Count; index++)
        {
            // Croise les branches lors de l'arrivée des perdants du tableau principal.
            var opponentIndex = incomingLosers.Count - 1 - index;
            var result = CreateMatch(
                _loserMatches,
                remainingPlayers[index],
                incomingLosers[opponentIndex],
                round,
                position: index + 1);

            winners.Add(result.Winner);
        }

        return winners;
    }

    private RoundResult PlayRound(
        IReadOnlyList<DrawSlot?> players,
        List<DrawMatch> matches,
        int round,
        bool preserveByes = false)
    {
        var winners = new List<DrawSlot?>();
        var losers = new List<DrawSlot?>();

        for (var index = 0; index < players.Count; index += 2)
        {
            var result = CreateMatch(
                matches,
                players[index],
                players[index + 1],
                round,
                position: index / 2 + 1,
                preserveBye: preserveByes);

            winners.Add(result.Winner);
            losers.Add(result.Loser);
        }

        return new RoundResult(winners, losers);
    }

    private MatchResult CreateMatch(
        List<DrawMatch> matches,
        DrawSlot? firstPlayer,
        DrawSlot? secondPlayer,
        int round,
        int position,
        bool preserveBye = false,
        bool isConditional = false)
    {
        if (firstPlayer is null && secondPlayer is null)
        {
            return new MatchResult(null, null);
        }

        var isBye = firstPlayer is null || secondPlayer is null;

        // Le loser bracket saute les branches vides ; les byes du premier tour principal restent des combats.
        if (isBye && !preserveBye)
        {
            return new MatchResult(firstPlayer ?? secondPlayer, null);
        }

        var match = new DrawMatch(
            Key: ++_nextMatchKey,
            Round: round,
            Position: position,
            SlotOne: firstPlayer,
            SlotTwo: secondPlayer,
            IsConditional: isConditional,
            IsBye: isBye);

        matches.Add(match);

        return new MatchResult(
            Winner: DrawSlot.ForWinner(match.Key),
            Loser: isBye ? null : DrawSlot.ForLoser(match.Key));
    }

    private void AddGrandFinals(DrawSlot? winnerChampion, DrawSlot? loserChampion, int round)
    {
        var firstFinal = CreateMatch(
            _winnerMatches,
            winnerChampion,
            loserChampion,
            round,
            position: 1);

        CreateMatch(
            _winnerMatches,
            firstFinal.Winner,
            firstFinal.Loser,
            round + 1,
            position: 1,
            isConditional: true);
    }

    private sealed record MatchResult(DrawSlot? Winner, DrawSlot? Loser);
    private sealed record RoundResult(List<DrawSlot?> Winners, List<DrawSlot?> Losers);
    private sealed record WinnerBracketResult(
        DrawSlot? Champion,
        IReadOnlyList<List<DrawSlot?>> LosersByRound,
        int NextRound);
}
