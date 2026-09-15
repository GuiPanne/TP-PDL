using LaTournante.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(IHealthService healthService) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = healthService.GetStatus() });
}
