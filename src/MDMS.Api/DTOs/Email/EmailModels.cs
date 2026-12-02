namespace MDMS.Api.DTOs.Email;

public sealed record MdmsEmail(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody,
    string? UserId = null,
    string? NotificationId = null
);

public sealed record EmailDeliveryResult(
    Guid DeliveryId,
    bool Accepted,
    bool StatusRecorded,
    string? ErrorMessage
);