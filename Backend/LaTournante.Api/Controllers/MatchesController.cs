using LaTournante.Api.Domain;
using LaTournante.Api.DTOs.Matches;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/matches")]
public sealed class MatchesController(IMatchService matchService, ITournamentAccessService accessService) : ControllerBase
{
    /// <summary>L'organisateur du tournoi (ou un administrateur) désigne le vainqueur d'un match ; l'arbre avance tout seul.</summary>
    [HttpPost("{id:int}/result")]
    [Authorize]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetResult(int id, SetMatchResultRequest request, CancellationToken cancellationToken)
    {
        await accessService.EnsureCanManageMatchAsync(id, TournamentViewer.From(User), cancellationToken);
        await matchService.SetWinnerAsync(id, request.WinnerUserId, cancellationToken);
        return NoContent();
    }
}
