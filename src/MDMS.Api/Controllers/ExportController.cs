using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/exports")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class ExportController : ControllerBase
{
    private readonly IReadService _service;

    public ExportController(
        IReadService service)
    {
        _service = service;
    }

    [HttpGet("meters")]
    public async Task<IActionResult> ExportMeters(
        CancellationToken ct)
    {
        var data = await _service.ExportCsvAsync(
            "meters",
            Request.Query,
            ct);

        return File(
            data,
            "text/csv; charset=utf-8",
            $"meters-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("audit-logs")]
    [Authorize(Policy = AuthPolicies.EnterpriseOnly)]
    public async Task<IActionResult> ExportAuditLogs(
        CancellationToken ct)
    {
        var data = await _service.ExportCsvAsync(
            "auditLogs",
            Request.Query,
            ct);

        return File(
            data,
            "text/csv; charset=utf-8",
            $"audit-logs-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("audit-logs/pdf")]
    [Authorize(Policy = AuthPolicies.EnterpriseOnly)]
    public async Task<IActionResult> ExportAuditPdf(
        CancellationToken ct)
    {
        var data = await _service.ExportAuditPdfAsync(
            Request.Query,
            ct);

        return File(
            data,
            "application/pdf",
            $"audit-logs-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }
}