using MDMS.Api.DTOs.Sms;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile/sms")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class SmsController : ControllerBase
{
    private readonly ISmsService _smsService;

    private readonly ICurrentUserService _currentUser;

    public SmsController(
        ISmsService smsService,
        ICurrentUserService currentUser)
    {
        _smsService = smsService;
        _currentUser = currentUser;
    }

    [HttpPost("test")]
    public async Task<ActionResult<SmsSendResult>>
        SendTestSms(CancellationToken ct)
    {
        var userId =
            _currentUser.GetRequired().UserId;

        var result =
            await _smsService.SendAsync(
                userId,
                null,
                ct);

        return Ok(result);
    }
}