using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Reports;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Api.Services.Implementations;
namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportController : ControllerBase
{
    private readonly IReportService _service;

    private readonly AuditEventWriter _auditWriter;

    public ReportController(
        IReportService service,
        AuditEventWriter auditWriter)
    {
        _service = service;
        _auditWriter = auditWriter;
    }

    [HttpPost("consumption")]
    [Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
    [RequirePermission(
    PermissionCatalog.ReportsGenerate)]
    public async Task<IActionResult> Generate(
        ConsumptionReportRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.GenerateAsync(
                request, ct));
    }

    [HttpPost("consumption/{format}")]
    [Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
    [RequirePermission(
    PermissionCatalog.ReportsGenerate)]
    [RequirePermission(
    PermissionCatalog.ReportsExport)]
    public async Task<IActionResult> Export(
        string format,
        ConsumptionReportRequest request,
        CancellationToken ct)
    {
        var data = await _service.ExportAsync(
            request,
            format,
            ct);

        var contentType = format == "pdf"
            ? "application/pdf"
            : "text/csv; charset=utf-8";

        await _auditWriter.WriteAsync(
            actorId: User.FindFirst(
                AuthClaims.UserId)?.Value,

            zoneId: User.FindFirst(
                AuthClaims.ZoneId)?.Value,

            action: "Export",

            resourceType: "ConsumptionReport",

            resourceId: "Collection",

            description:
                $"{format.ToUpperInvariant()} " +
                "consumption report generated.",

            result: "Success");

        return File(
            data,
            contentType,
            $"consumption-report-{DateTime.UtcNow:yyyyMMdd}.{format}");
    }

   [HttpGet("bills/{billId}/pdf")]
    [Authorize(Policy = AuthPolicies.CustomerOnly)]
    public async Task<IActionResult> BillPdf(
        string billId,
        CancellationToken ct)
    {
        var data = await _service.BillPdfAsync(
            billId,
            ct);

        await _auditWriter.WriteAsync(
            actorId: User.FindFirst(
                AuthClaims.UserId)?.Value,

            zoneId: User.FindFirst(
                AuthClaims.ZoneId)?.Value,

            action: "Export",

            resourceType: "Bill",

            resourceId: billId,

            description: "Electricity bill PDF generated.",

            result: "Success");

        return File(
            data,
            "application/pdf",
            "electricity-bill.pdf");
    }
}