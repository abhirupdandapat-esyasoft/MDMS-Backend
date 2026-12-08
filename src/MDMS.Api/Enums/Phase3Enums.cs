namespace MDMS.Api.Enums;

public enum PaymentOrderStatus
{
    Creating,
    Created,
    Attempted,
    Paid,
    CreationFailed,
    RequiresReconciliation
}

public enum PaymentStatus
{
    Created,
    Authorized,
    Captured,
    Failed,
    Refunded
}

public enum PaymentMethod
{
    Unknown,
    Upi,
    Card,
    NetBanking,
    Wallet,
    Other
}

public enum WebhookProcessingStatus
{
    Pending,
    Processed,
    Failed
}

public enum ScheduledJobStatus
{
    Running,
    Completed,
    Failed
}