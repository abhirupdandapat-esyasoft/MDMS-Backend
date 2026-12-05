namespace MDMS.Api.DTOs.Sms;

public sealed record SmsSendResult(
    string Outcome,
    string Message,
    Guid? DeliveryId = null,
    string? ProviderMessageId = null,
    bool StatusRecorded = true);