using LaTournante.Api.DTOs.Games;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/games")]
public sealed class GamesController(IGameService gameService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<GameResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GameResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await gameService.GetAllAsync(cancellationToken));
}
