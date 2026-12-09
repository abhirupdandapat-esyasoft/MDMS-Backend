namespace MDMS.Api.Hubs;

public static class MeterHubGroups
{
    public const string Enterprise =
        "meters:enterprise";

    public static string Zone(string zoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            zoneId);

        return $"meters:zone:{Uri.EscapeDataString(zoneId)}";
    }

    public static string Customer(
        string zoneId,
        string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            zoneId);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            userId);

        return
            $"meters:customer:" +
            $"{Uri.EscapeDataString(zoneId)}:" +
            $"{Uri.EscapeDataString(userId)}";
    }
}