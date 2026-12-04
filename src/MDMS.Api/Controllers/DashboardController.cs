using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController
    : ControllerBase
{
    private readonly IDashboardService _service;

    public DashboardController(
        IDashboardService service)
    {
        _service = service;
    }

    [HttpGet("admin")]
    [Authorize(Policy = AuthPolicies.Administrator)]
    public async Task<IActionResult> Admin(
        CancellationToken ct)
    {
        return Ok(
            await _service.GetAdminStatsAsync(ct));
    }

    [HttpGet("customer/{meterId}")]
    [Authorize(Policy = AuthPolicies.CustomerOnly)]
    public async Task<IActionResult> Customer(
        string meterId,
        CancellationToken ct)
    {
        return Ok(
            await _service.GetCustomerStatsAsync(
                meterId, ct));
    }

    [HttpGet("user-status-history")]
    [Authorize(Policy = AuthPolicies.EnterpriseOnly)]
    public async Task<IActionResult> UserHistory(
        CancellationToken ct)
    {
        return Ok(
            await _service.GetUserHistoryAsync(ct));
    }
}