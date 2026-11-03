using LaTournante.Api.DTOs.Tournaments;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/tournaments")]
public sealed class TournamentsController(
    IOpenTournamentService tournamentService,
    IUserTournamentService userTournamentService) : ControllerBase
{
    [HttpGet("open")]
    [ProducesResponseType<IReadOnlyList<OpenTournamentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OpenTournamentResponse>>> GetOpen(CancellationToken cancellationToken) =>
        Ok(await tournamentService.GetOpenAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<TournamentDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentDetailsResponse>> GetPublicById(int id, CancellationToken cancellationToken)
    {
        var tournament = await tournamentService.GetPublicByIdAsync(id, cancellationToken);
        return tournament is null ? NotFound() : Ok(tournament);
    }

    [HttpGet("user/{userId:int}")]
    [ProducesResponseType<IReadOnlyList<TournamentDetailsResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TournamentDetailsResponse>>> GetForUser(
        int userId,
        CancellationToken cancellationToken) =>
        Ok(await userTournamentService.GetForUserAsync(userId, cancellationToken));
}
