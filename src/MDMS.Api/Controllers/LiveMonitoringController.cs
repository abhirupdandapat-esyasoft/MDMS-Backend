using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/live-monitoring")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class LiveMonitoringController
    : ControllerBase
{
    private readonly ILiveMonitoringService _service;

    public LiveMonitoringController(
        ILiveMonitoringService service)
    {
        _service = service;
    }

    [HttpGet("meters")]
    public async Task<IActionResult> GetMeters(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        if (search?.Length > 100)
        {
            return BadRequest(new
            {
                message = "Search text is too long."
            });
        }

        var meters = await _service.GetMetersAsync(
            search,
            cancellationToken);

        return Ok(meters);
    }

    [HttpGet("meters/{meterId}/readings")]
    public async Task<IActionResult> GetRecentReadings(
        string meterId,
        CancellationToken cancellationToken,
        [FromQuery] int minutes = 15,
        [FromQuery] int limit = 120)
    {
        if (minutes < 1 || minutes > 60)
        {
            return BadRequest(new
            {
                message =
                    "Minutes must be between 1 and 60."
            });
        }

        if (limit < 1 || limit > 300)
        {
            return BadRequest(new
            {
                message =
                    "Limit must be between 1 and 300."
            });
        }

        var result =
            await _service.GetRecentReadingsAsync(
                meterId,
                minutes,
                limit,
                cancellationToken);

        if (result is null)
        {
            return NotFound(new
            {
                message = "Meter not found."
            });
        }

        return Ok(result);
    }
}