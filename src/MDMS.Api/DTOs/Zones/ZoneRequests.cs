using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Zones;

public class ZoneDetailsRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required]
    [MaxLength(250)]
    public string Location { get; set; } = "";

    [Required]
    [RegularExpression(
        @"\A[0-9]{6}\z",
        ErrorMessage = "Enter a six-digit pincode.")]
    public string Pincode { get; set; } = "";

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = "";

    [Required]
    [Range(-90.0, 90.0)]
    public double? Latitude { get; set; }

    [Required]
    [Range(-180.0, 180.0)]
    public double? Longitude { get; set; }
}

public sealed class CreateZoneRequest : ZoneDetailsRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string AdminName { get; set; } = "";

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string AdminEmail { get; set; } = "";

    [Required]
    [RegularExpression(
        @"\A\+?[0-9]{7,15}\z",
        ErrorMessage = "Enter a valid phone number.")]
    public string AdminPhone { get; set; } = "";
}

public sealed class ZoneStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }

    [Range(0, int.MaxValue)]
    public int? ExpectedActiveMeters { get; set; }
}

public sealed record ZoneWriteResult(
    string Id,
    string Message,
    bool? CredentialsEmailAccepted = null,
    int AffectedMeters = 0);