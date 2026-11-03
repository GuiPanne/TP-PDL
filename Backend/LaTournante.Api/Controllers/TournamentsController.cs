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
    [HttpPost]
    [ProducesResponseType<CreatedTournamentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedTournamentResponse>> Create(
        CreateTournamentRequest request,
        [FromServices] ITournamentCreationService creationService,
        CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created, await creationService.CreateAsync(request, cancellationToken));
        }
        catch (TournamentCreationException exception)
        {
            return new ObjectResult(new ValidationProblemDetails(exception.Errors) { Status = exception.StatusCode })
            {
                StatusCode = exception.StatusCode,
                ContentTypes = { "application/problem+json" }
            };
        }
    }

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
