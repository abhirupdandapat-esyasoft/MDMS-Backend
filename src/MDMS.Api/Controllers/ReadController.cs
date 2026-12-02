
using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class ReadController : ControllerBase
{
    private readonly IReadService _readService;

    public ReadController(IReadService readService)
    {
        _readService = readService;
    }

    [HttpGet("users")]
    public Task<IActionResult> GetUsers(
        CancellationToken ct)
        => Read("users", null, ct);

    [HttpGet("users/{id}")]
    public Task<IActionResult> GetUser(
        string id, CancellationToken ct)
        => Read("users", id, ct);

    [HttpGet("zones")]
    public Task<IActionResult> GetZones(
        CancellationToken ct)
        => Read("zones", null, ct);

    [HttpGet("zones/{id}")]
    public Task<IActionResult> GetZone(
        string id, CancellationToken ct)
        => Read("zones", id, ct);

    [HttpGet("meters")]
    public Task<IActionResult> GetMeters(
        CancellationToken ct)
        => Read("meters", null, ct);

    [HttpGet("meters/{id}")]
    public Task<IActionResult> GetMeter(
        string id, CancellationToken ct)
        => Read("meters", id, ct);

    [HttpGet("bills")]
    public Task<IActionResult> GetBills(
        CancellationToken ct)
        => Read("bills", null, ct);

    [HttpGet("bills/{id}")]
    public Task<IActionResult> GetBill(
        string id, CancellationToken ct)
        => Read("bills", id, ct);

    [HttpGet("billDays")]
    public Task<IActionResult> GetBillDays(
        CancellationToken ct)
        => Read("billDays", null, ct);

    [HttpGet("billDays/{id}")]
    public Task<IActionResult> GetBillDay(
        string id, CancellationToken ct)
        => Read("billDays", id, ct);

    [Authorize(
        Policy = AuthPolicies.Administrator)]
    [HttpGet("alerts")]
    public Task<IActionResult> GetAlerts(
        CancellationToken ct)
        => Read("alerts", null, ct);

    [Authorize(
        Policy = AuthPolicies.Administrator)]
    [HttpGet("alerts/{id}")]
    public Task<IActionResult> GetAlert(
        string id, CancellationToken ct)
        => Read("alerts", id, ct);

    [HttpGet("notifications")]
    public Task<IActionResult> GetNotifications(
        CancellationToken ct)
        => Read("notifications", null, ct);

    [HttpGet("notifications/{id}")]
    public Task<IActionResult> GetNotification(
        string id, CancellationToken ct)
        => Read("notifications", id, ct);

    [Authorize(
        Policy = AuthPolicies.EnterpriseOnly)]
    [HttpGet("auditLogs")]
    public Task<IActionResult> GetAuditLogs(
        CancellationToken ct)
        => Read("auditLogs", null, ct);

    [Authorize(
        Policy = AuthPolicies.EnterpriseOnly)]
    [HttpGet("auditLogs/{id}")]
    public Task<IActionResult> GetAuditLog(
        string id, CancellationToken ct)
        => Read("auditLogs", id, ct);

    [HttpGet("settings")]
    public Task<IActionResult> GetSettings(
        CancellationToken ct)
        => Read("settings", null, ct);

    [HttpGet("settings/{id}")]
    public Task<IActionResult> GetSetting(
        string id, CancellationToken ct)
        => Read("settings", id, ct);

    private async Task<IActionResult> Read(
        string resource,
        string? id,
        CancellationToken ct)
    {
        var result = await _readService.ReadAsync(
            resource,
            Request.Query,
            id,
            ct);

        return Ok(result);
    }
}
