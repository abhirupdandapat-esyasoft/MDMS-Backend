using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Analytics;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
[Route("api/analytics/heatmap")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class HeatmapController
    : ControllerBase
{
    private readonly IHeatmapService _service;

    public HeatmapController(
        IHeatmapService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<HeatmapResult>>
        Get(
            [FromQuery] string? range,
            [FromQuery] int? year,
            [FromQuery] int? month,
            CancellationToken ct)
    {
        return Ok(
            await _service.GetAsync(
                range,
                year,
                month,
                ct));
    }
}