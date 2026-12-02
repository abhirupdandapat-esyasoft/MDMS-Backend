namespace MDMS.Api.DTOs.Meters;

public sealed class MeterDto
{
    public string Id { get; init; } = "";
    public string OwnerId { get; init; } = "";
    public string OwnerName { get; init; } = "";
    public string ZoneId { get; init; } = "";
    public string ZoneName { get; init; } = "";
    public string Address { get; init; } = "";
    public string Status { get; init; } = "";
    public DateOnly InstalledDate { get; init; }
    public string TariffCategory { get; init; } = "";
    public decimal TariffRate { get; init; }
    public decimal LastReading { get; init; }
    public DateTime? LastSynced { get; init; }
}