
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;

    public HealthController(
        HealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }

    [HttpGet]
    public async Task<IActionResult> GetHealth(
        CancellationToken cancellationToken)
    {
        var report = await _healthCheckService
            .CheckHealthAsync(cancellationToken);

        var response = new
        {
            status = report.Status.ToString(),
            message = "MDMS API health check completed",
            application = "MDMS",
            phase = 2,
            timestamp = DateTime.UtcNow
        };

        if (report.Status == HealthStatus.Unhealthy)
        {
            return StatusCode(503, response);
        }

        return Ok(response);
    }
}
