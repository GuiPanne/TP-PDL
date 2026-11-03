using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Services;

internal sealed class MatchProgression(TournamentMatchWriter matchWriter)
{
    internal sealed record Completion(int WinnerUserId, int RunnerUpUserId);

    public Completion? Advance(
        Tournament tournament,
        TournamentMatch match,
        MatchPlayer winner,
        MatchPlayer loser,
        TournamentRoutes routes)
    {
        var winnerRoute = routes.Winners.SingleOrDefault(route => route.SourceMatchId == match.Id);
        var loserRoute = routes.Losers.SingleOrDefault(route => route.SourceMatchId == match.Id);
        var matches = tournament.GetMatches().ToDictionary(game => game.Id);

        if (winnerRoute is not null)
        {
            var next = FindDestination(matches, winnerRoute.TargetMatchId);

            // La première place de la grande finale appartient au champion du tableau gagnant.
            if (next.IsConditional && winner.Slot == 1)
            {
                if (MatchResultRules.WinnerSlot(next).HasValue)
                {
                    throw TournamentException.Conflict("La finale conditionnelle a déjà un résultat.");
                }

                matchWriter.RemoveUnusedFinal(tournament, next, routes);
                return CompletionIfFinished(tournament, winner.UserId, loser.UserId);
            }

            AdvancePlayer(next, winner.UserId, winnerRoute.Slot);
        }

        if (loserRoute is not null)
        {
            var next = FindDestination(matches, loserRoute.TargetMatchId);
            AdvancePlayer(next, loser.UserId, loserRoute.Slot);
        }

        return winnerRoute is null
            ? CompletionIfFinished(tournament, winner.UserId, loser.UserId)
            : null;
    }

    private static Completion? CompletionIfFinished(Tournament tournament, int winnerUserId, int runnerUpUserId)
    {
        var allMatchesResolved = tournament.GetMatches().All(match => MatchResultRules.WinnerSlot(match).HasValue);
        return allMatchesResolved ? new Completion(winnerUserId, runnerUpUserId) : null;
    }

    private static TournamentMatch FindDestination(IReadOnlyDictionary<int, TournamentMatch> matches, int matchId)
    {
        return matches.TryGetValue(matchId, out var match)
            ? match
            : throw TournamentException.Conflict("Une destination de match n'appartient pas au tournoi.");
    }

    private static void AdvancePlayer(TournamentMatch target, int userId, string destination)
    {
        if (MatchResultRules.WinnerSlot(target).HasValue)
        {
            throw TournamentException.Conflict("Le match de destination a déjà un résultat.");
        }

        var slot = MatchResultRules.SlotNumber(destination);
        var occupant = target.Players.SingleOrDefault(player => player.Slot == slot);
        if (occupant is not null)
        {
            if (occupant.UserId == userId)
            {
                return;
            }

            throw TournamentException.Conflict("La place de destination est déjà occupée.");
        }

        if (target.Players.Any(player => player.UserId == userId))
        {
            throw TournamentException.Conflict("Un joueur ne peut pas s'affronter lui-même.");
        }

        target.Players.Add(new MatchPlayer { UserId = userId, Slot = slot });
    }
}
