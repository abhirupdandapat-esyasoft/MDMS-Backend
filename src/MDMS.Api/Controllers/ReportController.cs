using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Reports;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportController : ControllerBase
{
    private readonly IReportService _service;

    public ReportController(
        IReportService service)
    {
        _service = service;
    }

    [HttpPost("consumption")]
    [Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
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
    public async Task<IActionResult> Export(
        string format,
        ConsumptionReportRequest request,
        CancellationToken ct)
    {
        var data = await _service.ExportAsync(
            request, format, ct);

        var contentType = format == "pdf"
            ? "application/pdf"
            : "text/csv; charset=utf-8";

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
            billId, ct);

        return File(
            data,
            "application/pdf",
            "electricity-bill.pdf");
    }
}