using LaTournante.Api.DTOs.Users;
using LaTournante.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(IUserProfileService profileService) : ControllerBase
{
    /// <summary>Profil d'un joueur et historique de ses tournois (réservé aux utilisateurs connectés).</summary>
    [HttpGet("{id:int}/profile")]
    [Authorize]
    [ProducesResponseType<PlayerProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlayerProfileResponse>> GetProfile(int id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var requesterId))
        {
            return Unauthorized();
        }

        var profile = await profileService.GetProfileAsync(id, requesterId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }
}
