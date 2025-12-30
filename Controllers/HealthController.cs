using Microsoft.AspNetCore.Mvc;

namespace AzureAppServicePOC.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            timestamp = DateTime.UtcNow.ToString("O")
        });
    }
}

