using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Domain;

public static class TournamentMatches
{
    public static IReadOnlyList<TournamentMatch> GetMatches(this Tournament tournament)
    {
        return tournament.Groups.SelectMany(group => group.Matches)
            .Concat(tournament.Brackets.SelectMany(bracket => bracket.Matches).Select(entry => entry.Match))
            .Distinct()
            .ToArray();
    }
}
