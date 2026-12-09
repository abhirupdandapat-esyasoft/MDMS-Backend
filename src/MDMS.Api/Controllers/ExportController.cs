using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Services.Implementations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/exports")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class ExportController : ControllerBase
{
    private readonly IReadService _service;

    private readonly AuditEventWriter _auditWriter;

    public ExportController(
        IReadService service,
        AuditEventWriter auditWriter)
    {
        _service = service;
        _auditWriter = auditWriter;
    }

    [HttpGet("meters")]
    [RequirePermission(
    PermissionCatalog.MetersExport)]
    public async Task<IActionResult> ExportMeters(
        CancellationToken ct)
    {
        var data = await _service.ExportCsvAsync(
            "meters",
            Request.Query,
            ct);

        await RecordExportAsync(
            "Meter",
            "CSV",
            data.LongLength);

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

        await RecordExportAsync(
            "AuditLog",
            "CSV",
            data.LongLength);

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

        await RecordExportAsync(
            "AuditLog",
            "PDF",
            data.LongLength);

        return File(
            data,
            "application/pdf",
            $"audit-logs-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }

    private Task RecordExportAsync(
        string resource,
        string format,
        long bytes)
    {
        return _auditWriter.WriteAsync(
            actorId: User.FindFirst(
                AuthClaims.UserId)?.Value,

            zoneId: User.FindFirst(
                AuthClaims.ZoneId)?.Value,

            action: "Export",

            resourceType: resource,

            resourceId: "Collection",

            description:
                $"{format} export generated. " +
                $"File size: {bytes} bytes.",

            result: "Success");
    }
}