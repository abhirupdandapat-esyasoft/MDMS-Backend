namespace MDMS.Api.Enums;

public enum UserRole
{
    EndUser,
    ZoneAdmin,
    EnterpriseAdmin
}

public enum BillStatus
{
    Paid,
    Pending,
    Overdue
}

public enum AlertSeverity
{
    Info,
    Warning,
    Critical
}

public enum AlertStatus
{
    Open,
    Acknowledged,
    Resolved
}

public enum NotificationType
{
    General,
    Bill,
    Alert,
    Account
}

public enum NotificationChannel
{
    Email,
    Sms
}

public enum DeliveryStatus
{
    Pending,
    Sent,
    Failed
}

public enum ThemeMode
{
    Light,
    Dark,
    System
}
