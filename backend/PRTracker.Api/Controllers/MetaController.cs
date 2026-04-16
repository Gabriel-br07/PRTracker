using Microsoft.AspNetCore.Mvc;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("")]
public sealed class MetaController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        name = "PRTracker",
        status = "running"
    });
}

