using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class SessionController
    : ControllerBase
{
    private readonly ISessionService _service;

    public SessionController(
        ISessionService service)
    {
        _service = service;
    }

    private string UserId =>
        User.FindFirst(AuthClaims.UserId)!.Value;

    private Guid SessionId =>
        Guid.Parse(
            User.FindFirst(AuthClaims.SessionId)!.Value);

    [HttpGet("session")]
    public async Task<IActionResult> GetSession(
        CancellationToken ct)
    {
        var session =
            await _service.GetStatusAsync(
                SessionId,
                UserId,
                ct);

        if (session is null)
        {
            return Unauthorized();
        }

        return Ok(session);
    }

    [HttpPost("session/activity")]
    public async Task<IActionResult> RecordActivity(
        CancellationToken ct)
    {
        var session =
            await _service.RecordActivityAsync(
                SessionId,
                UserId,
                ct);

        if (session is null)
        {
            return Unauthorized();
        }

        return Ok(session);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        CancellationToken ct)
    {
        await _service.RevokeAsync(
            SessionId,
            UserId,
            ct);

        return NoContent();
    }
}