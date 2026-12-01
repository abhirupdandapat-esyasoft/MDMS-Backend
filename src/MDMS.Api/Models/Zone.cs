
namespace MDMS.Api.Models;

public class Zone
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Pincode { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? AdminId { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? DeactivatedAt { get; set; }

    public User? Admin { get; set; }

    public ICollection<User> Users { get; set; }
        = new List<User>();

    public ICollection<Meter> Meters { get; set; }
        = new List<Meter>();

    public ZoneSettings? Settings { get; set; }
}
