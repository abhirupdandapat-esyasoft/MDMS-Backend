using MDMS.Api.BackgroundServices;
using MDMS.Api.DTOs.Auth;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[RequestSizeLimit(4096)]
public sealed class PasswordRecoveryController : ControllerBase
{
    private readonly PasswordResetQueue _queue;

    private readonly IPasswordResetService _service;

    public PasswordRecoveryController(
        PasswordResetQueue queue,
        IPasswordResetService service)
    {
        _queue = queue;
        _service = service;
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("password-forgot")]
    public IActionResult ForgotPassword(
        [FromBody] ForgotPasswordRequest request)
    {
        var queued = _queue.TryEnqueue(
            request.Email.Trim().ToLowerInvariant(),
            request.UseRazorPages);

        if (!queued)
        {
            return Problem(
                statusCode: 503,
                detail: "Too many pending requests. Try again shortly.");
        }

        return Accepted(new
        {
            message =
                "If an active account exists for this email, " +
                "you will receive a password reset link."
        });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("password-reset")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken ct)
    {
        await _service.ResetPasswordAsync(request, ct);

        return Ok(new
        {
            message =
                "Password reset successfully. " +
                "Please sign in with your new password."
        });
    }
}