using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartLiving.Api.Features.Health;

/// <summary>Liveness probe for containers (open without the gateway secret and without a token).</summary>
[ApiController]
[Tags("Health")]
[Route("health")]
[AllowAnonymous]
public sealed class CheckHealthEndpoint : ControllerBase
{
    [HttpGet]
    public IActionResult Handle() => Ok(new { service = "smartliving-core", status = "UP" });
}
