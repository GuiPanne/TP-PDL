using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Matches;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class MatchService(AppDbContext dbContext) : IMatchService
{
    private const string LoserBracket = "Loser Bracket";

    // ---------- Lecture du déroulé ----------

    public async Task<TournamentRunResponse?> GetRunAsync(int tournamentId, TournamentViewer viewer, CancellationToken cancellationToken)
    {
        var tournament = await dbContext.Tournaments
            .VisibleTo(viewer)
            .AsNoTracking()
            .AsSplitQuery()
            .Include(t => t.Status)
            .Include(t => t.Participants)
            .Include(t => t.Groups).ThenInclude(g => g.Players)
            .Include(t => t.Groups).ThenInclude(g => g.Matches).ThenInclude(m => m.Players)
            .Include(t => t.Brackets).ThenInclude(b => b.Matches).ThenInclude(bm => bm.Match).ThenInclude(m => m.Players)
            .SingleOrDefaultAsync(t => t.Id == tournamentId, cancellationToken);

        if (tournament is null)
        {
            return null;
        }

        var matchIds = tournament.Groups.SelectMany(g => g.Matches).Select(m => m.Id)
            .Concat(tournament.Brackets.SelectMany(b => b.Matches).Select(bm => bm.MatchId))
            .ToList();
        var winnerRoutes = await dbContext.Set<WinnerRoute>().AsNoTracking()
            .Where(r => matchIds.Contains(r.SourceMatchId))
            .ToDictionaryAsync(r => r.SourceMatchId, cancellationToken);
        var loserRoutes = await dbContext.Set<LoserRoute>().AsNoTracking()
            .Where(r => matchIds.Contains(r.SourceMatchId))
            .ToDictionaryAsync(r => r.SourceMatchId, cancellationToken);

        var players = new PlayerDirectory(await LoadUsersAsync(tournament, cancellationToken));

        RunMatchResponse ToResponse(TournamentMatch match, string stage, string? groupName, int? round, int? position) =>
            new(
                match.Id,
                stage,
                groupName,
                round,
                position,
                match.IsConditional,
                match.IsBye,
                PlayedAt: null,
                WinnerSlot(match),
                match.Players.OrderBy(p => p.Slot)
                    .Select(p => new RunMatchPlayerResponse(p.Slot, p.UserId, players.Pseudo(p.UserId), p.Score, players.IsFictional(p.UserId)))
                    .ToList(),
                winnerRoutes.TryGetValue(match.Id, out var winner) ? new MatchRouteResponse(winner.TargetMatchId, SlotNumber(winner.Slot)) : null,
                loserRoutes.TryGetValue(match.Id, out var loser) ? new MatchRouteResponse(loser.TargetMatchId, SlotNumber(loser.Slot)) : null);

        var groups = tournament.Groups.OrderBy(g => g.Name).ToList();
        var groupMatches = groups.SelectMany(g => g.Matches
            .OrderBy(m => m.GroupRound).ThenBy(m => m.GroupPosition).ThenBy(m => m.Id)
            .Select(m => ToResponse(m, "group", g.Name, m.GroupRound, m.GroupPosition)));

        var bracketMatches = tournament.Brackets
            .OrderBy(b => b.Type == LoserBracket)
            .SelectMany(b => b.Matches
                // La finale décisive n'apparaît que si elle doit être jouée (elle a reçu ses joueurs).
                .Where(bm => !bm.Match.IsConditional || bm.Match.Players.Count > 0)
                .OrderBy(bm => bm.Round).ThenBy(bm => bm.Position)
                .Select(bm => ToResponse(bm.Match, b.Type == LoserBracket ? "losers" : "winners", null, bm.Round, bm.Position)));

        var seeds = tournament.Participants.ToDictionary(p => p.UserId, p => p.Seed ?? int.MaxValue);
        var standings = groups.Select(g => new RunGroupResponse(g.Name, Standings(g, seeds, players))).ToList();

        var championId = tournament.IsFinished
            ? tournament.Participants.FirstOrDefault(p => p.FinalRank == 1)?.UserId
            : null;
        var champion = championId is int id
            ? new RunPlayerResponse(id, players.Pseudo(id), players.IsFictional(id))
            : null;

        return new TournamentRunResponse(
            tournament.Status.Label,
            tournament.IsFinished,
            champion,
            standings,
            groupMatches.Concat(bracketMatches).ToList());
    }

    /// <summary>Classement provisoire : victoires, puis seed (les matchs se jouent sans score). Qualifiés : poule terminée.</summary>
    private static List<RunStandingResponse> Standings(
        TournamentGroup group,
        IReadOnlyDictionary<int, int> seeds,
        PlayerDirectory players)
    {
        var decided = group.Matches.Where(m => WinnerSlot(m) is not null).ToList();
        // Un joueur n'est qualifié qu'une fois tous les matchs de sa poule joués.
        var isGroupComplete = group.Matches.Count > 0 && decided.Count == group.Matches.Count;

        return group.Players
            .Select(gp => new
            {
                gp.UserId,
                Played = decided.Count(m => m.Players.Any(p => p.UserId == gp.UserId)),
                Wins = decided.Count(m => WinnerId(m) == gp.UserId)
            })
            .OrderByDescending(row => row.Wins)
            .ThenBy(row => seeds.GetValueOrDefault(row.UserId, int.MaxValue))
            .ThenBy(row => row.UserId)
            .Select((row, index) => new RunStandingResponse(
                row.UserId,
                players.Pseudo(row.UserId),
                players.IsFictional(row.UserId),
                row.Played,
                row.Wins,
                Qualified: isGroupComplete && index < group.QualifiedPlayerCount))
            .ToList();
    }

    private async Task<Dictionary<int, User>> LoadUsersAsync(Tournament tournament, CancellationToken cancellationToken)
    {
        var userIds = tournament.Participants.Select(p => p.UserId)
            .Concat(tournament.Groups.SelectMany(g => g.Matches).SelectMany(m => m.Players).Select(p => p.UserId))
            .Concat(tournament.Brackets.SelectMany(b => b.Matches).SelectMany(bm => bm.Match.Players).Select(p => p.UserId))
            .Distinct()
            .ToList();

        return await dbContext.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    private sealed class PlayerDirectory(IReadOnlyDictionary<int, User> users)
    {
        public string Pseudo(int userId) => users.TryGetValue(userId, out var user) ? user.Pseudo ?? string.Empty : string.Empty;
        public bool IsFictional(int userId) => users.TryGetValue(userId, out var user) && user.IsGuest;
    }

    // ---------- Saisie d'un résultat ----------

    public async Task SetWinnerAsync(int matchId, int? winnerUserId, CancellationToken cancellationToken)
    {
        if (winnerUserId is null)
        {
            throw TournamentException.For("WinnerUserId", "Indique le vainqueur du match.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var tournamentId = await FindTournamentIdAsync(matchId, cancellationToken)
            ?? throw TournamentException.For("Id", "Match introuvable.", 404);

        // Deux résultats simultanés ne doivent pas placer deux joueurs dans la même place du match suivant.
        await dbContext.LockTournamentAsync(tournamentId, cancellationToken);

        var tournament = await dbContext.Tournaments
            .Include(t => t.Status)
            .Include(t => t.Participants)
            .SingleAsync(t => t.Id == tournamentId, cancellationToken);

        if (tournament.IsFinished || !TournamentRules.HasStatus(tournament, TournamentRules.RunningStatus))
        {
            throw TournamentException.Conflict("Le tournoi n'est pas en cours.");
        }

        var match = await dbContext.Set<TournamentMatch>()
            .Include(m => m.Players)
            .SingleAsync(m => m.Id == matchId, cancellationToken);

        if (WinnerSlot(match) is not null)
        {
            throw TournamentException.Conflict("Ce match a déjà un vainqueur.");
        }

        if (match.Players.Count != 2)
        {
            throw TournamentException.Conflict("Ce match attend encore ses deux joueurs.");
        }

        var winner = match.Players.SingleOrDefault(p => p.UserId == winnerUserId)
            ?? throw TournamentException.For("WinnerUserId", "Ce joueur ne participe pas à ce match.");
        var loser = match.Players.Single(p => p != winner);

        Decide(match, winner.Slot);

        // Un match de poule n'a pas de suite : l'arbre est généré à part, une fois toutes les poules jouées.
        if (match.GroupId is null)
        {
            await AdvanceAsync(tournament, match, winner.UserId, loser.UserId, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<int?> FindTournamentIdAsync(int matchId, CancellationToken cancellationToken)
    {
        var fromGroup = await dbContext.Set<TournamentMatch>()
            .Where(m => m.Id == matchId && m.GroupId != null)
            .Select(m => (int?)m.Group!.TournamentId)
            .SingleOrDefaultAsync(cancellationToken);

        return fromGroup ?? await dbContext.Set<BracketMatch>()
            .Where(bm => bm.MatchId == matchId)
            .Select(bm => (int?)bm.Bracket.TournamentId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Envoie le gagnant et le perdant d'un match d'arbre vers leurs matchs suivants (GAGNANT_VERS, PERDANT_VERS).</summary>
    private async Task AdvanceAsync(
        Tournament tournament,
        TournamentMatch match,
        int winnerId,
        int? loserId,
        CancellationToken cancellationToken)
    {
        var winnerRoute = await dbContext.Set<WinnerRoute>()
            .Include(r => r.Target).ThenInclude(t => t.Players)
            .SingleOrDefaultAsync(r => r.SourceMatchId == match.Id, cancellationToken);
        var loserRoute = await dbContext.Set<LoserRoute>()
            .Include(r => r.Target).ThenInclude(t => t.Players)
            .SingleOrDefaultAsync(r => r.SourceMatchId == match.Id, cancellationToken);

        // Dernier match, ou première finale gagnée par le champion du tableau gagnant (place 1) :
        // la finale décisive n'a pas lieu, le tournoi est terminé.
        var isDecisiveFinalSkipped = winnerRoute is not null && winnerRoute.Target.IsConditional && WinnerSlot(match) == 1;
        if (winnerRoute is null || isDecisiveFinalSkipped)
        {
            await FinishAsync(tournament, winnerId, loserId, cancellationToken);
            return;
        }

        await PlaceAsync(tournament, winnerRoute.Target, winnerId, SlotNumber(winnerRoute.Slot), cancellationToken);

        if (loserRoute is not null && loserId is int loser)
        {
            await PlaceAsync(tournament, loserRoute.Target, loser, SlotNumber(loserRoute.Slot), cancellationToken);
        }
    }

    private async Task PlaceAsync(
        Tournament tournament,
        TournamentMatch target,
        int userId,
        int slot,
        CancellationToken cancellationToken)
    {
        if (target.Players.Any(p => p.Slot == slot))
        {
            throw TournamentException.Conflict("La place suivante est déjà occupée : l'arbre est incohérent.");
        }

        target.Players.Add(new MatchPlayer { UserId = userId, Slot = slot });

        // Un bye qui reçoit son unique joueur est résolu d'office, et le joueur continue.
        if (target.IsBye && target.Players.Count == 1)
        {
            Decide(target, slot);
            await AdvanceAsync(tournament, target, userId, null, cancellationToken);
        }
    }

    private async Task FinishAsync(Tournament tournament, int championId, int? runnerUpId, CancellationToken cancellationToken)
    {
        tournament.IsFinished = true;

        var finished = await dbContext.TournamentStatuses
            .FirstOrDefaultAsync(s => s.Label.ToLower() == TournamentRules.FinishedStatus.ToLower(), cancellationToken);
        if (finished is not null)
        {
            tournament.StatusId = finished.Id;
            tournament.Status = finished;
        }

        // classement_final : champion (1), finaliste (2), puis les autres selon le stade où ils ont été éliminés.
        var ranks = await RankParticipantsAsync(tournament, championId, runnerUpId, cancellationToken);
        foreach (var participant in tournament.Participants)
        {
            if (ranks.TryGetValue(participant.UserId, out var rank))
            {
                participant.FinalRank = rank;
            }
        }
    }

    private async Task<Dictionary<int, int>> RankParticipantsAsync(
        Tournament tournament,
        int championId,
        int? runnerUpId,
        CancellationToken cancellationToken)
    {
        // Le dernier match vient d'être décidé en mémoire (pas encore enregistré) : EF renvoie l'instance suivie, à jour.
        var bracketMatches = await dbContext.Set<BracketMatch>()
            .Where(bm => bm.Bracket.TournamentId == tournament.Id)
            .Include(bm => bm.Match).ThenInclude(m => m.Players)
            .ToListAsync(cancellationToken);
        var matchIds = bracketMatches.Select(bm => bm.MatchId).ToList();

        var winnerRoutes = await dbContext.Set<WinnerRoute>()
            .Where(r => matchIds.Contains(r.SourceMatchId))
            .Select(r => new { r.SourceMatchId, r.TargetMatchId })
            .ToListAsync(cancellationToken);
        var loserRoutes = await dbContext.Set<LoserRoute>()
            .Where(r => matchIds.Contains(r.SourceMatchId))
            .Select(r => new { r.SourceMatchId, r.TargetMatchId })
            .ToListAsync(cancellationToken);
        var depths = TournamentRanking.Depths(
            matchIds,
            winnerRoutes.Concat(loserRoutes).Select(r => (r.SourceMatchId, r.TargetMatchId)));

        var eliminations = bracketMatches
            .Select(bm => bm.Match)
            .Where(m => m.Players.Count == 2 && WinnerSlot(m) is not null)
            .Select(m => new EliminationMatch(m.Players.Single(p => p.Slot != WinnerSlot(m)).UserId, depths[m.Id]))
            .ToList();

        return TournamentRanking.Compute(
            tournament.Participants.Select(p => p.UserId).ToList(),
            championId,
            runnerUpId,
            eliminations);
    }

    private static void Decide(TournamentMatch match, int winnerSlot)
    {
        match.PlayerOneWon = winnerSlot == 1;
        match.PlayerTwoWon = winnerSlot == 2;
    }

    private static int? WinnerSlot(TournamentMatch match) =>
        match.PlayerOneWon == true ? 1 : match.PlayerTwoWon == true ? 2 : null;

    private static int? WinnerId(TournamentMatch match) =>
        WinnerSlot(match) is int slot ? match.Players.FirstOrDefault(p => p.Slot == slot)?.UserId : null;

    private static int SlotNumber(string slot) => slot == "slot_2" ? 2 : 1;
}
