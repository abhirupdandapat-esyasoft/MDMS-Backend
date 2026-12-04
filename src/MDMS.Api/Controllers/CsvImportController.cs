using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Imports;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/imports")]
[Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
[RequestSizeLimit(2097152)]
public sealed class CsvImportController : ControllerBase
{
    private readonly ICsvImportService _service;

    public CsvImportController(
        ICsvImportService service)
    {
        _service = service;
    }

    [HttpPost("{kind}/preview")]
    public async Task<IActionResult> Preview(
        string kind,
        CsvImportRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.ProcessAsync(
            kind, request.Csv, false, ct));
    }

    [HttpPost("{kind}/commit")]
    public async Task<IActionResult> Commit(
        string kind,
        CsvImportRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.ProcessAsync(
            kind, request.Csv, true, ct));
    }
}