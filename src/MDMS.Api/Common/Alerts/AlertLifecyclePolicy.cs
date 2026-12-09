using MDMS.Api.Enums;

namespace MDMS.Api.Common.Alerts;

public static class AlertLifecyclePolicy
{
    public static bool CanAcknowledge(
        AlertStatus status)
    {
        return status == AlertStatus.Open;
    }

    public static bool CanResolve(
        AlertStatus status)
    {
        return status == AlertStatus.Acknowledged;
    }

    public static bool IsUnresolved(
        AlertStatus status)
    {
        return status == AlertStatus.Open
            || status == AlertStatus.Acknowledged;
    }

    public static bool IsValidResolutionNote(
        string? note)
    {
        return !string.IsNullOrWhiteSpace(note)
            && note.Trim().Length <= 2000;
    }
}