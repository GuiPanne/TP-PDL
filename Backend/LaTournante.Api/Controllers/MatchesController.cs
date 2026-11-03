using LaTournante.Api.DTOs.Matches;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/matches")]
public sealed class MatchesController(IMatchResultService matchResultService) : ControllerBase
{
    [HttpPost("{matchId:int}/result")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetResult(
        int matchId,
        SetMatchResultRequest request,
        CancellationToken cancellationToken)
    {
        await matchResultService.SetWinnerAsync(matchId, request.WinnerUserId!.Value, cancellationToken);
        return NoContent();
    }
}
