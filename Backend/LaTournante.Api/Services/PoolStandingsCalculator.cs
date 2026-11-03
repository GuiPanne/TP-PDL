using LaTournante.Api.Domain.Entities;
using LaTournante.Api.Domain;

namespace LaTournante.Api.Services;

internal static class PoolStandingsCalculator
{
    internal sealed record Standing(int UserId, int Played, int Wins, bool Qualified);

    public static IReadOnlyList<Standing> ReadStandings(Tournament tournament, TournamentGroup group)
    {
        var originalSeeds = tournament.Participants.ToDictionary(player => player.UserId, player => player.Seed ?? int.MaxValue);
        var standings = group.Players.ToDictionary(
            player => player.UserId,
            player => new PlayerStanding(player.UserId, originalSeeds.GetValueOrDefault(player.UserId, int.MaxValue)));
        var playedPairs = new HashSet<(int, int)>();
        var completedMatches = 0;

        foreach (var match in group.Matches)
        {
            var players = TryReadFinishedMatch(match, standings, playedPairs);
            if (players is null)
            {
                continue;
            }

            RecordFinishedMatch(match, players, standings);
            completedMatches++;
        }

        var expectedMatches = standings.Count * (standings.Count - 1) / 2;
        var isComplete = standings.Count >= 2 && group.Matches.Count == expectedMatches && completedMatches == expectedMatches;

        return OrderStandings(standings.Values)
            .Select((player, index) => new Standing(player.UserId, player.Games, player.Wins,
                isComplete && index < group.QualifiedPlayerCount))
            .ToArray();
    }

    public static Dictionary<int, int> RankQualifiers(Tournament tournament)
    {
        var originalSeeds = tournament.Participants.ToDictionary(
            player => player.UserId,
            player => player.Seed ?? int.MaxValue);

        var qualifiers = new List<QualifiedPlayer>();

        foreach (var group in tournament.Groups)
        {
            var standings = CalculateGroupStandings(group, originalSeeds);
            var qualifiedPlayers = OrderStandings(standings).Take(group.QualifiedPlayerCount);

            qualifiers.AddRange(qualifiedPlayers.Select((player, index) => new QualifiedPlayer(index + 1, player)));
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
            var players = TryReadFinishedMatch(match, standings, playedPairs) ?? throw InvalidMatch();
            RecordFinishedMatch(match, players, standings);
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

    private static MatchPlayer[]? TryReadFinishedMatch(
        TournamentMatch match,
        IReadOnlyDictionary<int, PlayerStanding> standings,
        HashSet<(int, int)> playedPairs)
    {
        if (!MatchResultRules.WinnerSlot(match).HasValue)
        {
            return null;
        }

        var players = match.Players.OrderBy(player => player.Slot).ToArray();
        if (!MatchResultRules.HasTwoPlayers(players))
        {
            return null;
        }

        var firstId = players[0].UserId;
        var secondId = players[1].UserId;

        if (firstId == secondId || !standings.ContainsKey(firstId) || !standings.ContainsKey(secondId))
        {
            return null;
        }

        var pair = (Math.Min(firstId, secondId), Math.Max(firstId, secondId));
        if (!playedPairs.Add(pair))
        {
            return null;
        }

        return players;
    }

    private static IOrderedEnumerable<PlayerStanding> OrderStandings(IEnumerable<PlayerStanding> standings)
    {
        return standings.OrderByDescending(player => player.Wins)
            .ThenByDescending(player => player.ScoreDifference)
            .ThenByDescending(player => player.PointsScored)
            .ThenBy(player => player.OriginalSeed)
            .ThenBy(player => player.UserId);
    }

    private static void RecordFinishedMatch(
        TournamentMatch match,
        IReadOnlyList<MatchPlayer> players,
        IReadOnlyDictionary<int, PlayerStanding> standings)
    {
        var first = players[0];
        var second = players[1];
        standings[first.UserId].RecordGame(first.Score ?? 0, second.Score ?? 0, match.PlayerOneWon == true);
        standings[second.UserId].RecordGame(second.Score ?? 0, first.Score ?? 0, match.PlayerTwoWon == true);
    }

    private static TournamentException InvalidMatch()
    {
        return TournamentException.Conflict("Tous les matchs de poule doivent avoir deux adversaires distincts et un résultat valide.");
    }

    private sealed record QualifiedPlayer(int GroupRank, PlayerStanding Player);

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
