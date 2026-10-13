using Microsoft.AspNetCore.Mvc;

namespace SmartLiving.Api.Features.Health;

/// <summary>Liveness probe for containers (open without the gateway secret).</summary>
[ApiController]
[Tags("Health")]
[Route("health")]
public sealed class CheckHealthEndpoint : ControllerBase
{
    [HttpGet]
    public IActionResult Handle() => Ok(new { service = "smartliving-core", status = "UP" });
}
