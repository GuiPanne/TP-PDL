using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

internal static class TournamentResponseMapper
{
    public static CreatedTournamentResponse ForCreation(
        Tournament tournament,
        IReadOnlyDictionary<int, TournamentPlayer> knownPlayers)
    {
        var registeredPlayers = tournament.Participants.OrderBy(player => player.Seed).ToArray();
        var playersBySeed = registeredPlayers.ToDictionary(player => player.Seed!.Value, player => player.UserId);

        var players = registeredPlayers.Select(player => new CreatedTournamentPlayer(
            Id: player.UserId,
            Pseudo: knownPlayers[player.UserId].Pseudo,
            Seed: player.Seed!.Value)).ToArray();

        var places = Enumerable.Range(1, tournament.PlayerCount).Select(seed => new CreatedTournamentSeed(
            Seed: seed,
            PlayerId: playersBySeed.TryGetValue(seed, out var playerId) ? playerId : null,
            GroupId: null)).ToArray();

        var groups = tournament.Groups.Select(group => new CreatedTournamentGroup(
            Id: group.Id,
            Name: group.Name,
            QualifiedPlayerCount: group.QualifiedPlayerCount,
            PlayerIds: [],
            Seeds: [],
            Matches: [])).ToArray();

        var brackets = tournament.Brackets.Select(bracket => new CreatedTournamentBracket(
            Id: bracket.Id,
            Type: bracket.Type,
            Matches: [])).ToArray();

        return new CreatedTournamentResponse(
            Id: tournament.Id,
            Name: tournament.Name,
            Description: tournament.Description,
            StartsAt: tournament.StartsAt,
            EndsAt: tournament.EndsAt,
            RegistrationClosesAt: tournament.RegistrationClosesAt,
            Category: tournament.Category,
            Game: tournament.Game,
            Location: tournament.Location,
            Status: tournament.Status.Label,
            PlayerCount: tournament.PlayerCount,
            HasGroups: tournament.HasGroups,
            HasLosersBracket: tournament.HasLosersBracket,
            IsPublic: tournament.IsPublic,
            Players: players,
            Seeds: places,
            Groups: groups,
            Brackets: brackets);
    }

    public static GeneratedTournamentResponse ForGeneration(
        Tournament tournament,
        IReadOnlyList<WinnerRoute> winnerRoutes,
        IReadOnlyList<LoserRoute> loserRoutes)
    {
        var matches = new MatchMapper(winnerRoutes, loserRoutes);
        var seedsByPlayer = tournament.Participants.ToDictionary(player => player.UserId, player => player.Seed ?? 0);

        var groups = tournament.Groups
            .OrderBy(group => group.Id)
            .Select(group => MapGroup(group, seedsByPlayer, matches))
            .ToArray();

        var brackets = tournament.Brackets
            .OrderBy(bracket => bracket.Id)
            .Select(bracket => MapBracket(bracket, matches))
            .ToArray();

        var hasEliminationMatches = tournament.Brackets.Any(bracket => bracket.Matches.Count > 0);
        var phase = tournament.HasGroups && !hasEliminationMatches ? "groups" : "elimination";

        return new GeneratedTournamentResponse(tournament.Id, tournament.Status.Label, phase, groups, brackets);
    }

    private static CreatedTournamentGroup MapGroup(
        TournamentGroup group,
        IReadOnlyDictionary<int, int> seedsByPlayer,
        MatchMapper matchMapper)
    {
        var matches = group.Matches
            .OrderBy(match => match.GroupRound)
            .ThenBy(match => match.GroupPosition)
            .Select(match => matchMapper.Map(match, match.GroupRound ?? 0, match.GroupPosition ?? 0))
            .ToArray();

        return new CreatedTournamentGroup(
            Id: group.Id,
            Name: group.Name,
            QualifiedPlayerCount: group.QualifiedPlayerCount,
            PlayerIds: group.Players.Select(player => player.UserId).ToArray(),
            Seeds: group.Players.Select(player => seedsByPlayer[player.UserId]).ToArray(),
            Matches: matches);
    }

    private static CreatedTournamentBracket MapBracket(TournamentBracket bracket, MatchMapper matchMapper)
    {
        var matches = bracket.Matches
            .OrderBy(match => match.Round)
            .ThenBy(match => match.Position)
            .Select(match => matchMapper.Map(match.Match, match.Round, match.Position))
            .ToArray();

        return new CreatedTournamentBracket(bracket.Id, bracket.Type, matches);
    }

    private sealed class MatchMapper
    {
        private readonly Dictionary<(int MatchId, string Slot), WinnerRoute> _winnerRoutes;
        private readonly Dictionary<(int MatchId, string Slot), LoserRoute> _loserRoutes;

        public MatchMapper(IReadOnlyList<WinnerRoute> winnerRoutes, IReadOnlyList<LoserRoute> loserRoutes)
        {
            _winnerRoutes = winnerRoutes.ToDictionary(route => (route.TargetMatchId, route.Slot));
            _loserRoutes = loserRoutes.ToDictionary(route => (route.TargetMatchId, route.Slot));
        }

        public CreatedTournamentMatch Map(TournamentMatch match, int round, int position)
        {
            return new CreatedTournamentMatch(
                Id: match.Id,
                Round: round,
                Position: position,
                IsConditional: match.IsConditional,
                SlotOne: MapSlot(match, 1),
                SlotTwo: MapSlot(match, 2),
                IsBye: match.IsBye,
                IsResolved: match.PlayerOneWon == true || match.PlayerTwoWon == true);
        }

        private CreatedMatchSlot? MapSlot(TournamentMatch match, int slot)
        {
            var player = match.Players.SingleOrDefault(player => player.Slot == slot);
            var destination = (match.Id, $"slot_{slot}");

            if (_winnerRoutes.TryGetValue(destination, out var winnerRoute))
            {
                return new CreatedMatchSlot("winner", player?.UserId, winnerRoute.SourceMatchId);
            }

            if (_loserRoutes.TryGetValue(destination, out var loserRoute))
            {
                return new CreatedMatchSlot("loser", player?.UserId, loserRoute.SourceMatchId);
            }

            if (player is not null)
            {
                return new CreatedMatchSlot("player", player.UserId);
            }

            return null;
        }
    }
}
