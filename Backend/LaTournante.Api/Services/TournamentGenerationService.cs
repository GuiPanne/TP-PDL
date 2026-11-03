using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public interface ITournamentGenerationService
{
    Task<GeneratedTournamentResponse> StartAsync(int id, CancellationToken cancellationToken);
    Task<GeneratedTournamentResponse> GenerateBracketAsync(int id, CancellationToken cancellationToken);
}

public sealed class TournamentGenerationService(AppDbContext db, TournamentDrawBuilder builder) : ITournamentGenerationService
{
    public Task<GeneratedTournamentResponse> StartAsync(int id, CancellationToken ct) => ExecuteAsync(id, false, ct);
    public Task<GeneratedTournamentResponse> GenerateBracketAsync(int id, CancellationToken ct) => ExecuteAsync(id, true, ct);

    private async Task<GeneratedTournamentResponse> ExecuteAsync(int id, bool afterGroups, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Sérialise les demandes de lancement/génération d'un même tournoi sur PostgreSQL.
        if (db.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id_tournoi FROM tournoi WHERE id_tournoi = {id} FOR UPDATE", ct);
        var tournament = await db.Tournaments.AsSplitQuery().Include(x => x.Status).Include(x => x.Participants)
            .Include(x => x.Groups).ThenInclude(x => x.Players)
            .Include(x => x.Groups).ThenInclude(x => x.Matches).ThenInclude(x => x.Players)
            .Include(x => x.Brackets).ThenInclude(x => x.Matches).ThenInclude(x => x.Match).ThenInclude(x => x.Players)
            .SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw TournamentCreationException.For("Id", "Tournoi introuvable.", 404);
        if (tournament.IsFinished) throw Conflict("Le tournoi est terminé.");
        if (afterGroups)
        {
            if (!tournament.HasGroups || !IsStatus(tournament, "En cours"))
                throw Conflict("Le tournoi doit être lancé et sa phase de poules terminée.");
            if (!tournament.Brackets.Any(x => x.Matches.Count > 0))
                AddElimination(tournament, RankQualifiers(tournament));
        }
        else
        {
            if (!IsStatus(tournament, "Inscriptions ouvertes") && !IsStatus(tournament, "En cours"))
                throw Conflict("Le statut du tournoi ne permet pas son lancement.");
            if (!tournament.Groups.Any(x => x.Matches.Count > 0) && !tournament.Brackets.Any(x => x.Matches.Count > 0))
            {
                var participants = tournament.Participants.OrderBy(x => x.Seed).ToArray();
                if (participants.Length != tournament.PlayerCount || participants.Any(x => x.Seed is null or < 1) ||
                    participants.Select(x => x.Seed).Distinct().Count() != participants.Length)
                    throw Conflict("Tous les joueurs doivent être inscrits avec des seeds positifs et distincts avant le lancement.");
                var ranked = participants.Select((player, index) => (Seed: index + 1, player.UserId)).ToDictionary(x => x.Seed, x => x.UserId);
                if (tournament.HasGroups) AddPools(tournament, ranked);
                else AddElimination(tournament, ranked);
                tournament.Status = await db.TournamentStatuses.OrderBy(x => x.Id).FirstOrDefaultAsync(x => x.Label.ToLower() == "en cours", ct)
                    ?? throw Conflict("Le statut 'En cours' doit être configuré en base.");
            }
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await ResponseAsync(tournament, ct);
    }

    private void AddPools(Tournament tournament, Dictionary<int, int> players)
    {
        var groups = tournament.Groups.OrderBy(x => x.Id).ToArray();
        if (groups.Length == 0) throw Conflict("Les poules ne sont pas configurées.");
        var plan = builder.Build(players.Keys.Order().ToArray(), groups.Length, groups[0].QualifiedPlayerCount,
            tournament.HasLosersBracket, includeBrackets: false);
        foreach (var group in plan.Groups)
        {
            var entity = groups[group.Index];
            if (entity.Players.Count > 0) db.RemoveRange(entity.Players);
            entity.Players = group.Seeds.Select(seed => new GroupPlayer { UserId = players[seed] }).ToList();
            foreach (var match in group.Matches)
                entity.Matches.Add(new TournamentMatch
                {
                    GroupRound = match.Round, GroupPosition = match.Position,
                    Players = [new() { UserId = players[match.SlotOne!.Seed!.Value], Slot = 1 },
                               new() { UserId = players[match.SlotTwo!.Seed!.Value], Slot = 2 }]
                });
        }
    }

    private void AddElimination(Tournament tournament, Dictionary<int, int> players)
    {
        var plan = builder.Build(players.Keys.Order().ToArray(), null, null, tournament.HasLosersBracket);
        var matches = new Dictionary<int, TournamentMatch>();
        foreach (var bracket in plan.Brackets)
        {
            var entity = tournament.Brackets.SingleOrDefault(x => x.Type == bracket.Type)
                ?? throw Conflict($"Arbre manquant : {bracket.Type}.");
            foreach (var match in bracket.Matches)
            {
                var game = new TournamentMatch { IsBye = match.IsBye, IsConditional = match.IsConditional };
                matches.Add(match.Key, game);
                entity.Matches.Add(new BracketMatch { Match = game, Round = match.Round, Position = match.Position });
            }
        }
        var routes = new List<WinnerRoute>();
        foreach (var match in plan.Brackets.SelectMany(x => x.Matches))
        {
            Connect(match.SlotOne, match.Key, 1);
            Connect(match.SlotTwo, match.Key, 2);
        }
        // Un bye est résolu immédiatement, sans score, et son unique joueur occupe la bonne place au tour suivant.
        foreach (var match in plan.Brackets.SelectMany(x => x.Matches).Where(x => x.IsBye))
        {
            var entity = matches[match.Key];
            var player = entity.Players.Single();
            entity.PlayerOneWon = player.Slot == 1;
            entity.PlayerTwoWon = player.Slot == 2;
            var route = routes.SingleOrDefault(x => ReferenceEquals(x.Source, entity));
            if (route is not null)
                route.Target.Players.Add(new MatchPlayer { UserId = player.UserId, Slot = route.Slot == "slot_1" ? 1 : 2 });
        }

        void Connect(DrawSlot? slot, int key, int position)
        {
            if (slot is null) return;
            if (slot.Source == "seed")
                matches[key].Players.Add(new MatchPlayer { UserId = players[slot.Seed!.Value], Slot = position });
            else if (slot.Source == "winner")
            {
                var route = new WinnerRoute { Source = matches[slot.MatchKey!.Value], Target = matches[key], Slot = $"slot_{position}" };
                routes.Add(route);
                db.Add(route);
            }
            else if (slot.Source == "loser")
                db.Add(new LoserRoute { Source = matches[slot.MatchKey!.Value], Target = matches[key], Slot = $"slot_{position}" });
        }
    }

    private sealed class Standing(int userId, int seed)
    {
        public int UserId { get; } = userId;
        public int Seed { get; } = seed;
        public int Games { get; set; }
        public int Wins { get; set; }
        public long Difference { get; set; }
        public long Scored { get; set; }
    }

    private static Dictionary<int, int> RankQualifiers(Tournament tournament)
    {
        var originalSeeds = tournament.Participants.ToDictionary(x => x.UserId, x => x.Seed ?? int.MaxValue);
        var qualified = new List<(int Rank, Standing Player)>();
        foreach (var group in tournament.Groups)
        {
            if (group.Players.Any(x => !originalSeeds.ContainsKey(x.UserId)))
                throw Conflict("Une poule contient un joueur qui n'est pas inscrit au tournoi.");
            var stats = group.Players.ToDictionary(x => x.UserId, x => new Standing(x.UserId, originalSeeds[x.UserId]));
            var n = stats.Count;
            if (n < 2 || group.QualifiedPlayerCount < 1 || group.QualifiedPlayerCount >= n || group.Matches.Count != n * (n - 1) / 2)
                throw Conflict("La phase de poules n'est pas complète.");
            var pairs = new HashSet<(int, int)>();
            foreach (var match in group.Matches)
            {
                var slots = match.Players.OrderBy(x => x.Slot).ToArray();
                if (slots.Length != 2 || slots[0].Slot != 1 || slots[1].Slot != 2 || slots[0].UserId == slots[1].UserId ||
                    !stats.ContainsKey(slots[0].UserId) || !stats.ContainsKey(slots[1].UserId) ||
                    !pairs.Add((Math.Min(slots[0].UserId, slots[1].UserId), Math.Max(slots[0].UserId, slots[1].UserId))) ||
                    (match.PlayerOneWon == true) == (match.PlayerTwoWon == true))
                    throw Conflict("Tous les matchs de poule doivent avoir deux adversaires distincts et un résultat valide.");
                for (var i = 0; i < 2; i++)
                {
                    var standing = stats[slots[i].UserId];
                    standing.Games++;
                    if (i == 0 ? match.PlayerOneWon == true : match.PlayerTwoWon == true) standing.Wins++;
                    standing.Scored += slots[i].Score ?? 0;
                    standing.Difference += (long)(slots[i].Score ?? 0) - (slots[1 - i].Score ?? 0);
                }
            }
            var ranked = stats.Values.OrderByDescending(x => x.Wins).ThenByDescending(x => x.Difference)
                .ThenByDescending(x => x.Scored).ThenBy(x => x.Seed).ThenBy(x => x.UserId).Take(group.QualifiedPlayerCount);
            qualified.AddRange(ranked.Select((player, index) => (index + 1, player)));
        }
        if (qualified.Count < 2) throw Conflict("Il faut au moins deux qualifiés.");
        // Le rang de poule est prioritaire. Les ratios compensent les poules de tailles différentes.
        return qualified.OrderBy(x => x.Rank).ThenByDescending(x => (decimal)x.Player.Wins / x.Player.Games)
            .ThenByDescending(x => (decimal)x.Player.Difference / x.Player.Games)
            .ThenByDescending(x => (decimal)x.Player.Scored / x.Player.Games)
            .ThenBy(x => x.Player.Seed).ThenBy(x => x.Player.UserId)
            .Select((entry, index) => (Seed: index + 1, entry.Player.UserId)).ToDictionary(x => x.Seed, x => x.UserId);
    }

    private async Task<GeneratedTournamentResponse> ResponseAsync(Tournament tournament, CancellationToken ct)
    {
        var bracketMatches = tournament.Brackets.SelectMany(x => x.Matches).Select(x => x.MatchId).ToArray();
        var winners = await db.Set<WinnerRoute>().Where(x => bracketMatches.Contains(x.TargetMatchId)).ToListAsync(ct);
        var losers = await db.Set<LoserRoute>().Where(x => bracketMatches.Contains(x.TargetMatchId)).ToListAsync(ct);
        CreatedTournamentMatch Match(TournamentMatch match, int round, int position)
        {
            CreatedMatchSlot? Slot(int slot)
            {
                var player = match.Players.SingleOrDefault(x => x.Slot == slot);
                var winner = winners.SingleOrDefault(x => x.TargetMatchId == match.Id && x.Slot == $"slot_{slot}");
                var loser = losers.SingleOrDefault(x => x.TargetMatchId == match.Id && x.Slot == $"slot_{slot}");
                return winner is not null ? new("winner", player?.UserId, winner.SourceMatchId)
                    : loser is not null ? new("loser", player?.UserId, loser.SourceMatchId)
                    : player is not null ? new("player", player.UserId) : null;
            }
            return new(match.Id, round, position, match.IsConditional, Slot(1), Slot(2), match.IsBye,
                match.PlayerOneWon == true || match.PlayerTwoWon == true);
        }
        var seeds = tournament.Participants.ToDictionary(x => x.UserId, x => x.Seed ?? 0);
        return new(tournament.Id, tournament.Status.Label,
            tournament.HasGroups && !tournament.Brackets.Any(x => x.Matches.Count > 0) ? "groups" : "elimination",
            tournament.Groups.OrderBy(x => x.Id).Select(group => new CreatedTournamentGroup(group.Id, group.Name, group.QualifiedPlayerCount,
                group.Players.Select(x => x.UserId).ToArray(), group.Players.Select(x => seeds[x.UserId]).ToArray(),
                group.Matches.OrderBy(x => x.GroupRound).ThenBy(x => x.GroupPosition)
                    .Select(x => Match(x, x.GroupRound ?? 0, x.GroupPosition ?? 0)).ToArray())).ToArray(),
            tournament.Brackets.OrderBy(x => x.Id).Select(bracket => new CreatedTournamentBracket(bracket.Id, bracket.Type,
                bracket.Matches.OrderBy(x => x.Round).ThenBy(x => x.Position).Select(x => Match(x.Match, x.Round, x.Position)).ToArray())).ToArray());
    }

    private static TournamentCreationException Conflict(string message) => TournamentCreationException.For("Tournament", message, 409);
    private static bool IsStatus(Tournament tournament, string label) => string.Equals(tournament.Status.Label, label, StringComparison.OrdinalIgnoreCase);
}
