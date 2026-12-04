namespace MDMS.Api.DTOs.Analytics;

public sealed record ZoneMapPoint(
    string ZoneId,
    string ZoneName,
    string Location,
    double Latitude,
    double Longitude,
    bool IsActive,
    int UserCount,
    int ActiveUserCount,
    decimal? MonthlyConsumption,
    int ReadingCount,
    int CriticalAlerts);

public sealed record ZoneMapResult(
    string Month,
    List<ZoneMapPoint> Zones);