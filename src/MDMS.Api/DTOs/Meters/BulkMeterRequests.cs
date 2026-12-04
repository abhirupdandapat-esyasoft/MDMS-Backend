using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Meters;

public sealed class BulkDeactivateRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(100)]
    public List<string> MeterIds { get; set; } = [];
}

public sealed record BulkDeactivateResult(
    int Requested,
    int Deactivated,
    int AlreadyInactive);