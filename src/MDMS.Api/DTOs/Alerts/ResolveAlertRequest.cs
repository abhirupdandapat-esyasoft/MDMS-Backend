using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Alerts;

public sealed class ResolveAlertRequest
{
    [Required]
    [MaxLength(2000)]
    public string Note { get; set; } = string.Empty;
}