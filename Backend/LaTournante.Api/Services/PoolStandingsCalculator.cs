using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Services;

internal static class PoolStandingsCalculator
{
    public static Dictionary<int, int> RankQualifiers(Tournament tournament)
    {
        var originalSeeds = tournament.Participants.ToDictionary(
            player => player.UserId,
            player => player.Seed ?? int.MaxValue);

        var qualifiers = new List<QualifiedPlayer>();

        foreach (var group in tournament.Groups)
        {
            var standings = CalculateGroupStandings(group, originalSeeds);
            var qualifiedPlayers = standings
                .OrderByDescending(player => player.Wins)
                .ThenByDescending(player => player.ScoreDifference)
                .ThenByDescending(player => player.PointsScored)
                .ThenBy(player => player.OriginalSeed)
                .ThenBy(player => player.UserId)
                .Take(group.QualifiedPlayerCount);

            qualifiers.AddRange(qualifiedPlayers.Select((player, index) => new QualifiedPlayer(group.Id, index + 1, player)));
        }

        if (qualifiers.Count < 2)
        {
            throw TournamentException.Conflict("Il faut au moins deux qualifiés.");
        }

        // Les premiers de poule passent avant les deuxièmes. Les ratios compensent les effectifs inégaux.
        var seededQualifiers = qualifiers
            .OrderBy(qualifier => qualifier.GroupRank)
            .ThenByDescending(qualifier => qualifier.Player.WinRate)
            .ThenByDescending(qualifier => qualifier.Player.ScoreDifferencePerGame)
            .ThenByDescending(qualifier => qualifier.Player.PointsPerGame)
            .ThenBy(qualifier => qualifier.Player.OriginalSeed)
            .ThenBy(qualifier => qualifier.Player.UserId)
            .ToArray();

        AvoidFirstRoundRematches(seededQualifiers);

        return seededQualifiers
            .Select((qualifier, index) => (Seed: index + 1, qualifier.Player.UserId))
            .ToDictionary(player => player.Seed, player => player.UserId);
    }

    private static IReadOnlyCollection<PlayerStanding> CalculateGroupStandings(
        TournamentGroup group,
        IReadOnlyDictionary<int, int> originalSeeds)
    {
        ValidateGroup(group, originalSeeds);

        var standings = group.Players.ToDictionary(
            player => player.UserId,
            player => new PlayerStanding(player.UserId, originalSeeds[player.UserId]));

        var playedPairs = new HashSet<(int, int)>();

        foreach (var match in group.Matches)
        {
            var players = ReadFinishedMatch(match, standings, playedPairs);
            var first = players[0];
            var second = players[1];

            standings[first.UserId].RecordGame(first.Score ?? 0, second.Score ?? 0, match.PlayerOneWon == true);
            standings[second.UserId].RecordGame(second.Score ?? 0, first.Score ?? 0, match.PlayerTwoWon == true);
        }

        return standings.Values;
    }

    private static void ValidateGroup(TournamentGroup group, IReadOnlyDictionary<int, int> originalSeeds)
    {
        if (group.Players.Any(player => !originalSeeds.ContainsKey(player.UserId)))
        {
            throw TournamentException.Conflict("Une poule contient un joueur qui n'est pas inscrit au tournoi.");
        }

        var playerCount = group.Players.Count;
        var expectedMatches = playerCount * (playerCount - 1) / 2;
        var hasValidQualifiers = group.QualifiedPlayerCount >= 1 && group.QualifiedPlayerCount < playerCount;

        if (playerCount < 2 || !hasValidQualifiers || group.Matches.Count != expectedMatches)
        {
            throw TournamentException.Conflict("La phase de poules n'est pas complète.");
        }
    }

    private static MatchPlayer[] ReadFinishedMatch(
        TournamentMatch match,
        IReadOnlyDictionary<int, PlayerStanding> standings,
        HashSet<(int, int)> playedPairs)
    {
        var players = match.Players.OrderBy(player => player.Slot).ToArray();

        if (players.Length != 2 || players[0].Slot != 1 || players[1].Slot != 2)
        {
            throw InvalidMatch();
        }

        var firstId = players[0].UserId;
        var secondId = players[1].UserId;

        if (firstId == secondId || !standings.ContainsKey(firstId) || !standings.ContainsKey(secondId))
        {
            throw InvalidMatch();
        }

        var pair = (Math.Min(firstId, secondId), Math.Max(firstId, secondId));
        if (!playedPairs.Add(pair))
        {
            throw InvalidMatch();
        }

        var hasExactlyOneWinner = (match.PlayerOneWon == true) != (match.PlayerTwoWon == true);
        if (!hasExactlyOneWinner)
        {
            throw InvalidMatch();
        }

        return players;
    }

    private static TournamentException InvalidMatch()
    {
        return TournamentException.Conflict("Tous les matchs de poule doivent avoir deux adversaires distincts et un résultat valide.");
    }

    /// <summary>
    /// Deux joueurs d'une même poule ne se retrouvent pas au premier tour de l'arbre quand c'est évitable :
    /// le joueur le moins bien classé du match est échangé avec un qualifié de même rang de poule (1er, 2e…).
    /// Les rangs de poule sont conservés : un premier de poule reste mieux placé qu'un deuxième.
    /// </summary>
    private static void AvoidFirstRoundRematches(QualifiedPlayer[] qualifiers)
    {
        var opponents = EliminationDrawBuilder.FirstRoundOpponents(qualifiers.Length);

        bool IsRematch(int index) =>
            opponents.TryGetValue(index, out var opponent) && qualifiers[opponent].GroupId == qualifiers[index].GroupId;

        // Chaque échange retenu supprime une revanche sans en créer : la boucle s'arrête.
        for (var pass = 0; pass < qualifiers.Length; pass++)
        {
            var rematch = Enumerable.Range(0, qualifiers.Length)
                .Where(index => IsRematch(index) && opponents[index] < index)
                .Select(index => (int?)index)
                .FirstOrDefault();

            if (rematch is not { } lower)
            {
                return;
            }

            var swapped = false;

            foreach (var candidate in Enumerable.Range(0, qualifiers.Length))
            {
                // Un exempté (bye) garde sa place : il ne fait pas partie des échanges.
                if (candidate == lower || candidate == opponents[lower] || !opponents.ContainsKey(candidate)
                    || qualifiers[candidate].GroupRank != qualifiers[lower].GroupRank)
                {
                    continue;
                }

                (qualifiers[lower], qualifiers[candidate]) = (qualifiers[candidate], qualifiers[lower]);

                if (!IsRematch(lower) && !IsRematch(candidate))
                {
                    swapped = true;
                    break;
                }

                (qualifiers[lower], qualifiers[candidate]) = (qualifiers[candidate], qualifiers[lower]);
            }

            if (!swapped)
            {
                return;
            }
        }
    }

    private sealed record QualifiedPlayer(int GroupId, int GroupRank, PlayerStanding Player);

    private sealed class PlayerStanding(int userId, int originalSeed)
    {
        public int UserId { get; } = userId;
        public int OriginalSeed { get; } = originalSeed;
        public int Games { get; private set; }
        public int Wins { get; private set; }
        public long ScoreDifference { get; private set; }
        public long PointsScored { get; private set; }

        public decimal WinRate => (decimal)Wins / Games;
        public decimal ScoreDifferencePerGame => (decimal)ScoreDifference / Games;
        public decimal PointsPerGame => (decimal)PointsScored / Games;

        public void RecordGame(int score, int opponentScore, bool won)
        {
            Games++;
            PointsScored += score;
            ScoreDifference += (long)score - opponentScore;

            if (won)
            {
                Wins++;
            }
        }
    }
}
