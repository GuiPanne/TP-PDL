using System.ComponentModel.DataAnnotations;

namespace LaTournante.Api.DTOs.Matches;

public sealed class SetMatchResultRequest
{
    [Required, Range(1, int.MaxValue)]
    public int? WinnerUserId { get; init; }
}
