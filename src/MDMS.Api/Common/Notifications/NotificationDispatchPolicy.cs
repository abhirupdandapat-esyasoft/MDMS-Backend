using MDMS.Api.Enums;

namespace MDMS.Api.Common.Notifications;

public static class NotificationDispatchPolicy
{
    public static bool IsSupported(
        NotificationType type)
    {
        return type is
            NotificationType.Bill
            or NotificationType.BillGenerated
            or NotificationType.PaymentDue
            or NotificationType.PaymentReceived
            or NotificationType.Alert
            or NotificationType.HighConsumption
            or NotificationType.Maintenance;
    }

    public static bool CanDeliver(
        bool userEnabled,
        bool enterpriseEnabled,
        bool zoneEnabled,
        bool accountActive,
        bool zoneActive)
    {
        return userEnabled
            && enterpriseEnabled
            && zoneEnabled
            && accountActive
            && zoneActive;
    }

    public static bool IsApprovedEmail(
        string? recipient,
        string? allowedRecipient)
    {
        return !string.IsNullOrWhiteSpace(recipient)
            && !string.IsNullOrWhiteSpace(
                allowedRecipient)
            && string.Equals(
                recipient.Trim(),
                allowedRecipient.Trim(),
                StringComparison.OrdinalIgnoreCase);
    }
}