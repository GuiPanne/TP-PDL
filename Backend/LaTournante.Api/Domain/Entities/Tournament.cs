namespace LaTournante.Api.Domain.Entities;

public class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? StartsAt { get; set; }
    public bool IsFinished { get; set; }
    public int PlayerCount { get; set; }
    public bool HasGroups { get; set; }
    public bool HasLosersBracket { get; set; }
    public DateTime? EndsAt { get; set; }
    public int StatusId { get; set; }
    public TournamentStatus Status { get; set; } = null!;
    public ICollection<TournamentParticipant> Participants { get; set; } = [];
}
