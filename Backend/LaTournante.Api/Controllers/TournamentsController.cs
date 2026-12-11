using LaTournante.Api.Domain;
using LaTournante.Api.DTOs.Matches;
using LaTournante.Api.DTOs.Tournaments;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/tournaments")]
public sealed class TournamentsController(
    ITournamentQueryService queryService,
    IUserTournamentService userTournamentService,
    ITournamentCreationService creationService,
    ITournamentGenerationService generationService,
    ITournamentRegistrationService registrationService,
    IFictionalPlayerService fictionalPlayerService,
    IMatchService matchService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<CreatedTournamentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedTournamentResponse>> Create(
        CreateTournamentRequest request,
        CancellationToken cancellationToken)
    {
        var tournament = await creationService.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tournament);
    }

    [HttpPost("{id:int}/start")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<GeneratedTournamentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GeneratedTournamentResponse>> Start(int id, CancellationToken cancellationToken)
    {
        var tournament = await generationService.StartAsync(id, cancellationToken);
        return Ok(tournament);
    }

    [HttpPost("{id:int}/bracket")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<GeneratedTournamentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GeneratedTournamentResponse>> GenerateBracket(int id, CancellationToken cancellationToken)
    {
        var tournament = await generationService.GenerateBracketAsync(id, cancellationToken);
        return Ok(tournament);
    }

    /// <summary>Le joueur connecté rejoint le tournoi (il est identifié par son jeton, jamais par le corps de la requête).</summary>
    [HttpPost("{id:int}/participants")]
    [Authorize]
    [ProducesResponseType<TournamentRegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TournamentRegistrationResponse>> Join(int id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthorized();
        }

        var registration = await registrationService.JoinAsync(id, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, registration);
    }

    /// <summary>Démonstration : l'administrateur remplit des places avec des joueurs fictifs (comptes invités).</summary>
    [HttpPost("{id:int}/fictional-players")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<IReadOnlyList<TournamentPlayerResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<TournamentPlayerResponse>>> AddFictionalPlayers(
        int id,
        FictionalPlayersRequest request,
        CancellationToken cancellationToken)
    {
        var players = await fictionalPlayerService.AddAsync(id, request.Pseudos, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, players);
    }

    /// <summary>Pseudos libres à proposer pour des joueurs fictifs (aucun compte du site ne les utilise).</summary>
    [HttpGet("fictional-players/suggestions")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> SuggestFictionalPseudos(
        [FromQuery] int count,
        CancellationToken cancellationToken) =>
        Ok(await fictionalPlayerService.SuggestAsync(count, cancellationToken));

    [HttpDelete("{id:int}/fictional-players/{userId:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveFictionalPlayer(int id, int userId, CancellationToken cancellationToken)
    {
        await fictionalPlayerService.RemoveAsync(id, userId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/matches")]
    [ProducesResponseType<TournamentRunResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentRunResponse>> GetMatches(int id, CancellationToken cancellationToken)
    {
        var run = await matchService.GetRunAsync(id, cancellationToken);
        return run is null ? NotFound() : Ok(run);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TournamentDetailsResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TournamentDetailsResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var tournaments = await queryService.GetAllAsync(cancellationToken);
        return Ok(tournaments);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<TournamentDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentDetailsResponse>> GetPublicById(int id, CancellationToken cancellationToken)
    {
        var tournament = await queryService.GetPublicByIdAsync(id, cancellationToken);

        if (tournament is null)
        {
            return NotFound();
        }

        return Ok(tournament);
    }

    [HttpGet("{id:int}/players")]
    [ProducesResponseType<IReadOnlyList<TournamentPlayerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TournamentPlayerResponse>>> GetPlayers(int id, CancellationToken cancellationToken)
    {
        var players = await queryService.GetPlayersAsync(id, cancellationToken);
        return players is null ? NotFound() : Ok(players);
    }

    /// <summary>Tournois à venir du joueur connecté (il est identifié par son jeton, jamais par l'URL).</summary>
    [HttpGet("me/upcoming")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<TournamentDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<TournamentDetailsResponse>>> GetMyUpcoming(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthorized();
        }

        return Ok(await userTournamentService.GetUpcomingForUserAsync(userId, cancellationToken));
    }

    [HttpGet("user/{userId:int}")]
    [ProducesResponseType<IReadOnlyList<TournamentDetailsResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TournamentDetailsResponse>>> GetForUser(
        int userId,
        CancellationToken cancellationToken)
    {
        var tournaments = await userTournamentService.GetForUserAsync(userId, cancellationToken);
        return Ok(tournaments);
    }
}