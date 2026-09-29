using Microsoft.AspNetCore.Mvc;

namespace SmartLiving.Api.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { service = "smartliving-core", status = "UP" });
}
