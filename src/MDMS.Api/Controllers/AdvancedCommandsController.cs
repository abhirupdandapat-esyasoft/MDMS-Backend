using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Commands;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/bulk-commands/{requestId}")]
[Authorize(Policy = AuthPolicies.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdvancedCommandsController(IAdvancedCommandService service) : ControllerBase
{
    [HttpPost("retry")]
    [RequirePermission(PermissionCatalog.CommandsView)]
    [RequirePermission(PermissionCatalog.CommandsCreate)]
    [RequirePermission(PermissionCatalog.CommandsRetry)]
    public async Task<IActionResult> Retry(
        string requestId,
        [FromBody] RetryBulkCommandDto dto,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key header is required." });
        try
        {
            var result = await service.RetryAsync(requestId, dto, idempotencyKey, cancellationToken);
            if (result is null) return NotFound();
            if (result.IsReplay) return Ok(result);
            return Accepted(result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("analytics")]
    [RequirePermission(PermissionCatalog.CommandsView)]
    public async Task<IActionResult> Analytics(string requestId, CancellationToken cancellationToken)
    {
        var result = await service.GetAnalyticsAsync(requestId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("export")]
    [RequirePermission(PermissionCatalog.CommandsView)]
    [RequirePermission(PermissionCatalog.CommandsExport)]
    public async Task<IActionResult> Export(string requestId, CancellationToken cancellationToken)
    {
        var result = await service.ExportAsync(requestId, cancellationToken);
        if (result is null) return NotFound();
        return File(result.Content, "text/csv; charset=utf-8", result.FileName);
    }
}
