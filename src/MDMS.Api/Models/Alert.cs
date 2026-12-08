
using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class Alert
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string ZoneId { get; set; } =
        string.Empty;

    public string? MeterId { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string Message { get; set; } =
        string.Empty;

    public string Type { get; set; } =
        string.Empty;

    public AlertSeverity Severity { get; set; }

    public AlertStatus Status { get; set; } =
        AlertStatus.Open;

    public bool IsAutomaticallyGenerated { get; set; }

    public string? RuleKey { get; set; }

    public decimal? ObservedValue { get; set; }

    public decimal? ThresholdValue { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? LastDetectedAt { get; set; }

    public DateTime? AcknowledgedAt { get; set; }

    public string? AcknowledgedById { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public string? ResolvedById { get; set; }

    public string? ResolutionNote { get; set; }

    public Zone Zone { get; set; } = null!;

    public Meter? Meter { get; set; }

    public User? AcknowledgedBy { get; set; }

    public User? ResolvedBy { get; set; }
}
