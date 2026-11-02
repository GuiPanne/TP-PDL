using LaTournante.Api.DTOs.Tournaments;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/tournaments")]
public sealed class TournamentsController(IOpenTournamentService tournamentService) : ControllerBase
{
    [HttpGet("open")]
    [ProducesResponseType<IReadOnlyList<OpenTournamentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OpenTournamentResponse>>> GetOpen(CancellationToken cancellationToken) =>
        Ok(await tournamentService.GetOpenAsync(cancellationToken));
}
