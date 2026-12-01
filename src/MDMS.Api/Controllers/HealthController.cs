
using MDMS.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public HealthController(
        HealthCheckService healthCheckService,
        ApplicationDbContext context,
        IWebHostEnvironment environment)
    {
        _healthCheckService = healthCheckService;
        _context = context;
        _environment = environment;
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

    [HttpGet("database")]
    public async Task<IActionResult> GetDatabaseHealth(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var connected = await _context.Database
            .CanConnectAsync(cancellationToken);

        var response = new
        {
            status = connected ? "Connected" : "Disconnected",
            provider = "PostgreSQL",
            database = "mdms_db",
            timestamp = DateTime.UtcNow
        };

        if (!connected)
        {
            return StatusCode(503, response);
        }

        return Ok(response);
    }
}
