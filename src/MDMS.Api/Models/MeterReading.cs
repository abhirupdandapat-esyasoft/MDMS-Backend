
namespace MDMS.Api.Models;

public class MeterReading
{
    public long Id { get; set; }

    public string MeterId { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; }

    public decimal ConsumptionKwh { get; set; }

    public decimal? CumulativeReading { get; set; }

    public Meter Meter { get; set; } = null!;
}
