using System.Text.Json.Serialization;

namespace MDMS.Api.DTOs.Read;

public sealed class UserReadDto
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Role { get; init; } = "";
    public string? ZoneId { get; init; }
    public string Status { get; init; } = "";
    public int MeterCount { get; init; }
}

public sealed class ZoneReadDto
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string? AdminId { get; init; }
    public string AdminName { get; init; } = "";
    public string Location { get; init; } = "";
    public string Pincode { get; init; } = "";
    public string Description { get; init; } = "";
    public string Status { get; init; } = "";
    public int TotalMeters { get; init; }
    public int ActiveMeters { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
}

public sealed class BillReadDto
{
    public string Id { get; init; } = "";
    public string MeterId { get; init; } = "";
    public string UserId { get; init; } = "";
    public string ZoneId { get; init; } = "";
    public string Month { get; init; } = "";
    public DateOnly GeneratedDate { get; init; }
    public DateOnly DueDate { get; init; }
    public decimal Consumption { get; init; }
    public decimal Amount { get; init; }
    public string Status { get; init; } = "";
    public DateOnly? PaidDate { get; init; }
}

public sealed class BillDayReadDto
{
    public string Id { get; init; } = "";
    public string BillId { get; init; } = "";
    public string MeterId { get; init; } = "";
    public DateOnly Date { get; init; }
    public decimal Reading { get; init; }
    public decimal Consumption { get; init; }
    public decimal Cost { get; init; }
    public string Notes { get; init; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? EnergyCharge { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? FixedCharge { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? TaxAmount { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? LateFee { get; set; }
}

public sealed class AlertReadDto
{
    public string Id { get; init; } = "";
    public string ZoneId { get; init; } = "";
    public string ZoneName { get; init; } = "";
    public string? MeterId { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public string Severity { get; init; } = "";
    public string Status { get; init; } = "";
    public DateTime CreatedAt { get; init; }
}

public sealed class NotificationReadDto
{
    public string Id { get; init; } = "";
    public string UserId { get; init; } = "";
    public string Type { get; init; } = "";
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public bool Read { get; init; }
}

public sealed class AuditLogReadDto
{
    public string Id { get; init; } = "";

    public DateTime Timestamp { get; init; }

    public string? UserId { get; init; }

    public string UserName { get; init; } = "";

    public string? ZoneId { get; init; }

    public string Action { get; init; } = "";

    public string Resource { get; init; } = "";

    public string ResourceId { get; init; } = "";

    public string Description { get; init; } = "";

    public string Status { get; init; } = "";

    public string? OldValues { get; init; }

    public string? NewValues { get; init; }
}

public sealed class SettingsReadDto
{
    public int? PasswordResetExpiryMinutes { get; init; }
    public string Id { get; init; } = "";
    public string Scope { get; init; } = "";

    public string? UserId { get; init; }
    public string? ZoneId { get; init; }

    public decimal? HighConsumptionThreshold { get; init; }
    public decimal? LowConsumptionThreshold { get; init; }
    public int? AbnormalReadingFrequency { get; init; }
    public int? InactiveMeterDays { get; init; }

    public int? DataRetentionMonths { get; init; }
    public int? AuditRetentionMonths { get; init; }
    public int? AutoLogoutMinutes { get; init; }

    public string? Timezone { get; init; }
    public string? Language { get; init; }
    public string? Currency { get; init; }
    public string? Theme { get; init; }

    public bool EmailNotifications { get; init; }
    public bool SmsNotifications { get; init; }
}

public sealed class CustomerZoneReadDto
{
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";
}