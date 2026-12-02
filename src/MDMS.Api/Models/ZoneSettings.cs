
namespace MDMS.Api.Models;

public class ZoneSettings
{
    public string ZoneId { get; set; } = string.Empty;

    public decimal HighConsumptionThreshold { get; set; } = 100;

    public decimal CriticalConsumptionThreshold { get; set; } = 200;

    public int OfflineThresholdMinutes { get; set; } = 60;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Zone Zone { get; set; } = null!;
}
