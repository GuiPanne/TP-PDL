namespace LaTournante.Api.Domain.Entities;

public class TournamentParticipant
{
    public int TournamentId { get; set; }
    public int UserId { get; set; }
    public int? Seed { get; set; }
    public int? FinalRank { get; set; }
    public Tournament Tournament { get; set; } = null!;
}
