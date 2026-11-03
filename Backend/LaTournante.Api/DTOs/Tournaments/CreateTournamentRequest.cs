using System.ComponentModel.DataAnnotations;

namespace LaTournante.Api.DTOs.Tournaments;

public sealed class CreateTournamentRequest
{
    [Required, StringLength(50)]
    public string Name { get; init; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; init; }
    [Required]
    public DateTimeOffset? StartsAt { get; init; }
    public DateTimeOffset? EndsAt { get; init; }
    public DateTimeOffset? RegistrationClosesAt { get; init; }
    [StringLength(50)]
    public string? Category { get; init; }
    [StringLength(50)]
    public string? Game { get; init; }
    [StringLength(100)]
    public string? Location { get; init; }
    [Range(2, 512)]
    public int? PlayerCount { get; init; }
    [MaxLength(512)]
    public List<int>? PlayerIds { get; init; } = [];
    public bool HasGroups { get; init; }
    public int? GroupCount { get; init; }
    public int? QualifiedPerGroup { get; init; }
    public bool HasLosersBracket { get; init; }
    public bool IsPublic { get; init; } = true;
}
