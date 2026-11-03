using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Data;

// Prépare les entités EF. Le service appelant garde la responsabilité de la transaction et de SaveChanges.
public sealed class TournamentMatchWriter(AppDbContext dbContext)
{
    public void RemoveUnusedFinal(Tournament tournament, TournamentMatch final, TournamentRoutes routes)
    {
        dbContext.RemoveRange(routes.Winners.Where(route => route.SourceMatchId == final.Id || route.TargetMatchId == final.Id));
        dbContext.RemoveRange(routes.Losers.Where(route => route.SourceMatchId == final.Id || route.TargetMatchId == final.Id));

        foreach (var bracket in tournament.Brackets)
        {
            var entry = bracket.Matches.SingleOrDefault(entry => entry.MatchId == final.Id);
            if (entry is not null)
            {
                bracket.Matches.Remove(entry);
                dbContext.Remove(entry);
            }
        }

        dbContext.RemoveRange(final.Players);
        dbContext.Remove(final);
    }

    public void WriteGroups(
        Tournament tournament,
        IReadOnlyList<DrawGroup> groupPlans,
        IReadOnlyDictionary<int, int> playersBySeed)
    {
        var groups = tournament.Groups.OrderBy(group => group.Id).ToArray();

        foreach (var plan in groupPlans)
        {
            var group = groups[plan.Index];
            dbContext.RemoveRange(group.Players);

            group.Players = plan.Seeds.Select(seed => new GroupPlayer
            {
                UserId = playersBySeed[seed]
            }).ToList();

            foreach (var match in plan.Matches)
            {
                group.Matches.Add(new TournamentMatch
                {
                    GroupRound = match.Round,
                    GroupPosition = match.Position,
                    Players =
                    [
                        CreateSeedPlayer(match.SlotOne!, 1, playersBySeed),
                        CreateSeedPlayer(match.SlotTwo!, 2, playersBySeed)
                    ]
                });
            }
        }
    }

    public void WriteElimination(
        Tournament tournament,
        IReadOnlyList<DrawBracket> bracketPlans,
        IReadOnlyDictionary<int, int> playersBySeed)
    {
        var matches = CreateMatchEntities(tournament, bracketPlans);
        var winnerRoutes = new Dictionary<TournamentMatch, WinnerRoute>();

        foreach (var match in bracketPlans.SelectMany(bracket => bracket.Matches))
        {
            var targetMatch = matches[match.Key];
            ConnectSlot(match.SlotOne, targetMatch, 1, matches, playersBySeed, winnerRoutes);
            ConnectSlot(match.SlotTwo, targetMatch, 2, matches, playersBySeed, winnerRoutes);
        }

        foreach (var bye in matches.Values.Where(match => match.IsBye))
        {
            ResolveBye(bye, winnerRoutes);
        }
    }

    private static Dictionary<int, TournamentMatch> CreateMatchEntities(
        Tournament tournament,
        IReadOnlyList<DrawBracket> bracketPlans)
    {
        var bracketsByType = tournament.Brackets.ToDictionary(bracket => bracket.Type);
        var matches = new Dictionary<int, TournamentMatch>();

        foreach (var plan in bracketPlans)
        {
            var bracket = bracketsByType[plan.Type];

            foreach (var match in plan.Matches)
            {
                var entity = new TournamentMatch
                {
                    IsBye = match.IsBye,
                    IsConditional = match.IsConditional
                };

                matches.Add(match.Key, entity);
                bracket.Matches.Add(new BracketMatch
                {
                    Match = entity,
                    Round = match.Round,
                    Position = match.Position
                });
            }
        }

        return matches;
    }

    private void ConnectSlot(
        DrawSlot? source,
        TournamentMatch targetMatch,
        int position,
        IReadOnlyDictionary<int, TournamentMatch> matches,
        IReadOnlyDictionary<int, int> playersBySeed,
        Dictionary<TournamentMatch, WinnerRoute> winnerRoutes)
    {
        if (source is null)
        {
            return;
        }

        var targetSlot = $"slot_{position}";

        switch (source.Source)
        {
            case "seed":
                targetMatch.Players.Add(CreateSeedPlayer(source, position, playersBySeed));
                break;

            case "winner":
                var winnerRoute = new WinnerRoute
                {
                    Source = matches[source.MatchKey!.Value],
                    Target = targetMatch,
                    Slot = targetSlot
                };

                winnerRoutes.Add(winnerRoute.Source, winnerRoute);
                dbContext.Add(winnerRoute);
                break;

            case "loser":
                dbContext.Add(new LoserRoute
                {
                    Source = matches[source.MatchKey!.Value],
                    Target = targetMatch,
                    Slot = targetSlot
                });
                break;

            default:
                throw new InvalidOperationException($"Source de match inconnue : {source.Source}.");
        }
    }

    private static MatchPlayer CreateSeedPlayer(
        DrawSlot source,
        int position,
        IReadOnlyDictionary<int, int> playersBySeed)
    {
        return new MatchPlayer
        {
            UserId = playersBySeed[source.Seed!.Value],
            Slot = position
        };
    }

    private static void ResolveBye(
        TournamentMatch bye,
        IReadOnlyDictionary<TournamentMatch, WinnerRoute> winnerRoutes)
    {
        var player = bye.Players.Single();
        bye.PlayerOneWon = player.Slot == 1;
        bye.PlayerTwoWon = player.Slot == 2;

        if (!winnerRoutes.TryGetValue(bye, out var route))
        {
            return;
        }

        // Le joueur avance sans score ; le combat de bye reste conservé dans l'arbre.
        route.Target.Players.Add(new MatchPlayer
        {
            UserId = player.UserId,
            Slot = route.Slot == "slot_1" ? 1 : 2
        });
    }
}
