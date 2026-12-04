using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationController
    : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationController(
        INotificationService service)
    {
        _service = service;
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(
        CancellationToken ct)
    {
        var unreadCount =
            await _service.GetUnreadCountAsync(ct);

        return Ok(new
        {
            unreadCount
        });
    }

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> MarkAsRead(
        string id,
        CancellationToken ct)
    {
        await _service.MarkAsReadAsync(id, ct);

        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken ct)
    {
        var updated =
            await _service.MarkAllAsReadAsync(ct);

        return Ok(new
        {
            updated
        });
    }
}