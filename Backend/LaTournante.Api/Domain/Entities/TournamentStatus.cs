namespace LaTournante.Api.Domain.Entities;

public class TournamentStatus
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
}
