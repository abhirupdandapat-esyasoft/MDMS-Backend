namespace MDMS.Api.DTOs.Meters;

public sealed record MeterDto(
    string Id,
    string OwnerId,
    string OwnerName,
    string ZoneId,
    string ZoneName,
    string Address,
    string Status,
    DateOnly InstalledDate,
    string TariffCategory,
    decimal TariffRate,
    decimal LastReading,
    DateTime? LastSynced
);