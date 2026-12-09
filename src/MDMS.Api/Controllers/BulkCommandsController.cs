using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Commands;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/bulk-commands")]
[Authorize(Policy = AuthPolicies.Administrator)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class BulkCommandsController
    : ControllerBase
{
    private readonly IBulkCommandService _service;

    public BulkCommandsController(
        IBulkCommandService service)
    {
        _service = service;
    }

    [HttpPost]
    [RequirePermission(
        PermissionCatalog.BulkCommandsCreate)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBulkCommandDto request,

        [FromHeader(Name = "Idempotency-Key")]
        string? idempotencyKey,

        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.CreateAsync(
                request,
                idempotencyKey ?? string.Empty,
                cancellationToken);

            if (result.IsReplay)
            {
                return Ok(result);
            }

            return AcceptedAtAction(
                nameof(GetDetails),
                new
                {
                    requestId = result.RequestId
                },
                result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    [HttpGet]
    [RequirePermission(
        PermissionCatalog.BulkCommandsView)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetHistoryAsync(
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{requestId}")]
    [RequirePermission(
        PermissionCatalog.BulkCommandsView)]
    public async Task<IActionResult> GetDetails(
        string requestId,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailsAsync(
            requestId,
            cancellationToken);

        return result is null
            ? NotFound()
            : Ok(result);
    }
}
