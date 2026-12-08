using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class PaymentWebhookEvent
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string ProviderEventId { get; set; } =
        string.Empty;

    public string EventType { get; set; } =
        string.Empty;

    public string? RazorpayOrderId { get; set; }

    public string? RazorpayPaymentId { get; set; }

    public string PayloadHash { get; set; } =
        string.Empty;

    public WebhookProcessingStatus Status { get; set; } =
        WebhookProcessingStatus.Pending;

    public int ProcessingAttempts { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime ReceivedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }
}