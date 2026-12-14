namespace LaTournante.Api.Services;

/// <summary>Un match d'arbre joué : son perdant, et la « profondeur » du match dans l'arbre (voir <see cref="TournamentRanking.Depths"/>).</summary>
public readonly record struct EliminationMatch(int LoserId, int Depth);

/// <summary>
/// Classement final d'un tournoi (classement_final). Classement « à égalité » : les joueurs éliminés au même stade
/// partagent la même place (deux demi-finalistes battus sont 3es, les quatre quarts-finalistes battus sont 5es...).
/// </summary>
public static class TournamentRanking
{
    /// <summary>
    /// Profondeur de chaque match : 0 s'il ne dépend d'aucun autre, sinon 1 + la plus grande profondeur des matchs
    /// qui l'alimentent (gagnant ou perdant). Plus un match est profond, plus il se joue tard.
    /// </summary>
    public static Dictionary<int, int> Depths(IReadOnlyCollection<int> matchIds, IEnumerable<(int Source, int Target)> routes)
    {
        var sourcesOf = routes.ToLookup(route => route.Target, route => route.Source);
        var depths = new Dictionary<int, int>();

        int DepthOf(int matchId)
        {
            if (depths.TryGetValue(matchId, out var known))
            {
                return known;
            }

            var depth = sourcesOf[matchId].Select(DepthOf).DefaultIfEmpty(-1).Max() + 1;
            depths[matchId] = depth;
            return depth;
        }

        foreach (var matchId in matchIds)
        {
            DepthOf(matchId);
        }

        return depths;
    }

    /// <summary>
    /// Place de chaque participant : 1 pour le champion, 2 pour le finaliste, puis les autres joueurs de l'arbre selon
    /// le match le plus tardif qu'ils ont perdu. Les joueurs qui n'ont jamais atteint l'arbre (non qualifiés à
    /// l'issue des poules) partagent la dernière place.
    /// </summary>
    public static Dictionary<int, int> Compute(
        IReadOnlyCollection<int> participantIds,
        int championId,
        int? runnerUpId,
        IReadOnlyCollection<EliminationMatch> eliminations)
    {
        var ranks = new Dictionary<int, int> { [championId] = 1 };
        if (runnerUpId is int runnerUp)
        {
            ranks[runnerUp] = 2;
        }

        var lastLossDepth = eliminations
            .GroupBy(elimination => elimination.LoserId)
            .ToDictionary(group => group.Key, group => group.Max(elimination => elimination.Depth));

        var others = participantIds.Where(id => !ranks.ContainsKey(id)).ToList();
        var inBracket = others.Where(lastLossDepth.ContainsKey).ToList();

        foreach (var id in inBracket)
        {
            ranks[id] = 3 + inBracket.Count(other => lastLossDepth[other] > lastLossDepth[id]);
        }

        foreach (var id in others.Where(id => !lastLossDepth.ContainsKey(id)))
        {
            ranks[id] = 3 + inBracket.Count;
        }

        return ranks;
    }
}
