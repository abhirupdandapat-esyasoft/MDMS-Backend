using MDMS.Api.DTOs.Email;

namespace MDMS.Api.Services.Interfaces;

public interface IEmailService
{
    Task<EmailDeliveryResult> SendAsync(
        MdmsEmail email,
        CancellationToken ct = default
    );
}