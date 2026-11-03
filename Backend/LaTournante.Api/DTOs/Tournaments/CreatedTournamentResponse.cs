using LaTournante.Api.Domain;

namespace LaTournante.Api.DTOs.Tournaments;

public sealed record CreatedTournamentResponse(
    int Id,
    string Name,
    string? Description,
    DateTime? StartsAt,
    DateTime? EndsAt,
    DateTime? RegistrationClosesAt,
    string? Category,
    string? Game,
    string? Location,
    string Status,
    int PlayerCount,
    bool HasGroups,
    bool HasLosersBracket,
    bool IsPublic,
    IReadOnlyList<CreatedTournamentPlayer> Players,
    IReadOnlyList<CreatedTournamentSeed> Seeds,
    IReadOnlyList<CreatedTournamentGroup> Groups,
    IReadOnlyList<CreatedTournamentBracket> Brackets)
{
    public int? GroupCount => HasGroups ? Groups.Count : null;
    public int? QualifiedPerGroup => HasGroups ? Groups.First().QualifiedPlayerCount : null;
    public int QualifierCount => HasGroups ? Groups.Sum(group => group.QualifiedPlayerCount) : PlayerCount;
    public int BracketSize => TournamentBracketMath.Calculate(QualifierCount).BracketSize;
    public int ByeCount => BracketSize - QualifierCount;
    public IReadOnlyList<string> BracketTypes => Brackets.Select(bracket => bracket.Type).ToArray();
    public string StatusLabel => Status;
    public bool IsFinished => false;
}
