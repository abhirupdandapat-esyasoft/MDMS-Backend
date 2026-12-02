namespace MDMS.Api.Models;

public class Meter
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string MeterNumber { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public string ZoneId { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string TariffCategory { get; set; } = string.Empty;

    public decimal TariffRate { get; set; }

    public decimal LastReading { get; set; }

    public DateTime InstalledAt { get; set; }

    public DateTime? LastReadingAt { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? DeactivatedAt { get; set; }

    public User Owner { get; set; } = null!;

    public Zone Zone { get; set; } = null!;

    public ICollection<MeterReading> Readings { get; set; }
        = new List<MeterReading>();

    public ICollection<Bill> Bills { get; set; }
        = new List<Bill>();
}