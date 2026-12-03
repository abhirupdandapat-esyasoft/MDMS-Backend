using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Meters;

public class MeterDetailsRequest
{
    [Required]
    [MaxLength(64)]
    public string OwnerId { get; set; } = "";

    [Required]
    [StringLength(500, MinimumLength = 5)]
    public string Address { get; set; } = "";

    [Required]
    [RegularExpression(
        @"\A(Residential|Commercial)\z",
        ErrorMessage = "Select a valid tariff category.")]
    public string TariffCategory { get; set; } = "";

    [Required]
    [Range(typeof(decimal), "0", "1000000")]
    public decimal? TariffRate { get; set; }

    [Required]
    public DateOnly? InstalledDate { get; set; }
}

public sealed class CreateMeterRequest
    : MeterDetailsRequest
{
    [Required]
    [RegularExpression(
        @"\A[A-Za-z0-9-]{1,64}\z",
        ErrorMessage = "Enter a valid meter number.")]
    public string MeterNumber { get; set; } = "";
}

public sealed class MeterStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
}

public sealed record MeterWriteResult(
    string Id,
    string Message);