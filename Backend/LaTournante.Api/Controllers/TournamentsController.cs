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
    IMatchService matchService,
    ITournamentAccessService accessService) : ControllerBase
{
    private TournamentViewer Viewer => TournamentViewer.From(User);

    /// <summary>Tout compte connecté peut créer un tournoi : il en devient l'organisateur.</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType<CreatedTournamentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedTournamentResponse>> Create(
        CreateTournamentRequest request,
        CancellationToken cancellationToken)
    {
        if (Viewer.UserId is not { } organizerId)
        {
            return Unauthorized();
        }

        var tournament = await creationService.CreateAsync(request, organizerId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tournament);
    }

    [HttpPost("{id:int}/start")]
    [Authorize]
    [ProducesResponseType<GeneratedTournamentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GeneratedTournamentResponse>> Start(int id, CancellationToken cancellationToken)
    {
        await accessService.EnsureCanManageTournamentAsync(id, Viewer, cancellationToken);
        var tournament = await generationService.StartAsync(id, cancellationToken);
        return Ok(tournament);
    }

    [HttpPost("{id:int}/bracket")]
    [Authorize]
    [ProducesResponseType<GeneratedTournamentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GeneratedTournamentResponse>> GenerateBracket(int id, CancellationToken cancellationToken)
    {
        await accessService.EnsureCanManageTournamentAsync(id, Viewer, cancellationToken);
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
        if (Viewer.UserId is not { } userId)
        {
            return Unauthorized();
        }

        var registration = await registrationService.JoinAsync(id, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, registration);
    }

    /// <summary>Le joueur connecté se désinscrit, tant que les inscriptions sont ouvertes.</summary>
    [HttpDelete("{id:int}/participants")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Leave(int id, CancellationToken cancellationToken)
    {
        if (Viewer.UserId is not { } userId)
        {
            return Unauthorized();
        }

        await registrationService.LeaveAsync(id, userId, cancellationToken);
        return NoContent();
    }

    /// <summary>Démonstration : l'organisateur remplit des places avec des joueurs fictifs (comptes invités).</summary>
    [HttpPost("{id:int}/fictional-players")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<TournamentPlayerResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<TournamentPlayerResponse>>> AddFictionalPlayers(
        int id,
        FictionalPlayersRequest request,
        CancellationToken cancellationToken)
    {
        await accessService.EnsureCanManageTournamentAsync(id, Viewer, cancellationToken);
        var players = await fictionalPlayerService.AddAsync(id, request.Pseudos, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, players);
    }

    /// <summary>Pseudos libres à proposer pour des joueurs fictifs (aucun compte du site ne les utilise).</summary>
    [HttpGet("fictional-players/suggestions")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> SuggestFictionalPseudos(
        [FromQuery] int count,
        CancellationToken cancellationToken) =>
        Ok(await fictionalPlayerService.SuggestAsync(count, cancellationToken));

    [HttpDelete("{id:int}/fictional-players/{userId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveFictionalPlayer(int id, int userId, CancellationToken cancellationToken)
    {
        await accessService.EnsureCanManageTournamentAsync(id, Viewer, cancellationToken);
        await fictionalPlayerService.RemoveAsync(id, userId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/matches")]
    [ProducesResponseType<TournamentRunResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentRunResponse>> GetMatches(int id, CancellationToken cancellationToken)
    {
        var run = await matchService.GetRunAsync(id, Viewer, cancellationToken);
        return run is null ? NotFound() : Ok(run);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TournamentDetailsResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TournamentDetailsResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var tournaments = await queryService.GetAllAsync(cancellationToken);
        return Ok(tournaments);
    }

    /// <summary>Un tournoi public, ou un tournoi privé pour son organisateur et les administrateurs.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<TournamentDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentDetailsResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var tournament = await queryService.GetByIdAsync(id, Viewer, cancellationToken);
        return tournament is null ? NotFound() : Ok(tournament);
    }

    [HttpGet("{id:int}/players")]
    [ProducesResponseType<IReadOnlyList<TournamentPlayerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TournamentPlayerResponse>>> GetPlayers(int id, CancellationToken cancellationToken)
    {
        var players = await queryService.GetPlayersAsync(id, Viewer, cancellationToken);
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

    /// <summary>Tournois créés par le compte connecté, privés compris.</summary>
    [HttpGet("created")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<TournamentDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<TournamentDetailsResponse>>> GetCreated(CancellationToken cancellationToken)
    {
        if (Viewer.UserId is not { } userId)
        {
            return Unauthorized();
        }

        return Ok(await userTournamentService.GetCreatedByAsync(userId, cancellationToken));
    }

    /// <summary>Tournois auxquels un compte est inscrit : réservé à ce compte et aux administrateurs.</summary>
    [HttpGet("user/{userId:int}")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<UserTournamentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UserTournamentResponse>>> GetForUser(
        int userId,
        CancellationToken cancellationToken)
    {
        var viewer = Viewer;
        if (!viewer.IsAdmin && viewer.UserId != userId)
        {
            return Forbid();
        }

        var tournaments = await userTournamentService.GetForUserAsync(userId, cancellationToken);
        return Ok(tournaments);
    }
}