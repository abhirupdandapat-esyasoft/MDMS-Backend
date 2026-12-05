using MDMS.Api.DTOs.Sms;

namespace MDMS.Api.Services.Interfaces;

public interface ISmsService
{
    Task<SmsSendResult> SendAsync(
        string userId,
        string? notificationId = null,
        CancellationToken ct = default);
}