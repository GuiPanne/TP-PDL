namespace LaTournante.Api.Domain;

public sealed record TournamentBracketInfo(
    int QualifierCount,
    int BracketSize,
    int ByeCount);

public static class TournamentBracketMath
{
    public static TournamentBracketInfo Calculate(int qualifiers)
    {
        if (qualifiers is < 2 or > 512)
        {
            throw new ArgumentOutOfRangeException(nameof(qualifiers));
        }

        var bracketSize = 2;
        while (bracketSize < qualifiers)
        {
            bracketSize *= 2;
        }

        return new TournamentBracketInfo(
            QualifierCount: qualifiers,
            BracketSize: bracketSize,
            ByeCount: bracketSize - qualifiers);
    }
}
