using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

internal sealed class TournamentRunMapper(
    IReadOnlyDictionary<int, TournamentPlayer> players,
    TournamentRoutes routes)
{
    private readonly Dictionary<int, WinnerRoute> _winnerRoutes = routes.Winners.ToDictionary(route => route.SourceMatchId);
    private readonly Dictionary<int, LoserRoute> _loserRoutes = routes.Losers.ToDictionary(route => route.SourceMatchId);

    public static TournamentRunResponse Map(
        Tournament tournament,
        IReadOnlyDictionary<int, TournamentPlayer> players,
        TournamentRoutes routes)
    {
        var mapper = new TournamentRunMapper(players, routes);
        var groups = tournament.Groups.OrderBy(group => group.Id)
            .Select(group => mapper.MapGroup(tournament, group))
            .ToArray();

        var matches = new List<TournamentRunMatchResponse>();
        foreach (var group in tournament.Groups.OrderBy(group => group.Id))
        {
            foreach (var match in group.Matches.OrderBy(match => match.GroupRound).ThenBy(match => match.GroupPosition).ThenBy(match => match.Id))
            {
                matches.Add(mapper.MapMatch(match, "group", group.Name, round: null, position: null));
            }
        }

        foreach (var bracket in tournament.Brackets.OrderBy(bracket => bracket.Id))
        {
            var stage = bracket.Type == "Loser Bracket" ? "losers" : "winners";
            foreach (var entry in bracket.Matches.OrderBy(entry => entry.Round).ThenBy(entry => entry.Position))
            {
                matches.Add(mapper.MapMatch(entry.Match, stage, groupName: null, entry.Round, entry.Position));
            }
        }

        return new TournamentRunResponse(
            Status: tournament.Status.Label,
            IsFinished: tournament.IsFinished,
            Champion: mapper.MapChampion(tournament),
            Groups: groups,
            Matches: matches);
    }

    private TournamentGroupStandingResponse MapGroup(Tournament tournament, TournamentGroup group)
    {
        var standings = PoolStandingsCalculator.ReadStandings(tournament, group)
            .Select(player => new TournamentStandingResponse(
                UserId: player.UserId,
                Pseudo: Pseudo(player.UserId),
                Played: player.Played,
                Wins: player.Wins,
                Qualified: player.Qualified))
            .ToArray();

        return new TournamentGroupStandingResponse(group.Name, standings);
    }

    private TournamentRunMatchResponse MapMatch(
        TournamentMatch match,
        string stage,
        string? groupName,
        int? round,
        int? position)
    {
        var matchPlayers = match.Players.OrderBy(player => player.Slot)
            .Select(player => new TournamentRunPlayerResponse(player.Slot, player.UserId, Pseudo(player.UserId), player.Score))
            .ToArray();

        _winnerRoutes.TryGetValue(match.Id, out var winnerRoute);
        _loserRoutes.TryGetValue(match.Id, out var loserRoute);

        return new TournamentRunMatchResponse(
            Id: match.Id,
            Stage: stage,
            GroupName: groupName,
            Round: round,
            Position: position,
            PlayedAt: match.ScheduledAt,
            WinnerSlot: MatchResultRules.WinnerSlot(match),
            Players: matchPlayers,
            WinnerGoesTo: winnerRoute is null ? null : Destination(winnerRoute.TargetMatchId, winnerRoute.Slot),
            LoserGoesTo: loserRoute is null ? null : Destination(loserRoute.TargetMatchId, loserRoute.Slot));
    }

    private TournamentChampionResponse? MapChampion(Tournament tournament)
    {
        if (!tournament.IsFinished)
        {
            return null;
        }

        var champion = tournament.Participants.FirstOrDefault(player => player.FinalRank == 1);
        return champion is null ? null : new TournamentChampionResponse(champion.UserId, Pseudo(champion.UserId));
    }

    private string Pseudo(int userId)
    {
        return players.TryGetValue(userId, out var player) && player.Pseudo is not null
            ? player.Pseudo
            : $"Joueur {userId}";
    }

    private static TournamentMatchDestination Destination(int matchId, string slot)
    {
        return new TournamentMatchDestination(matchId, MatchResultRules.SlotNumber(slot));
    }
}
