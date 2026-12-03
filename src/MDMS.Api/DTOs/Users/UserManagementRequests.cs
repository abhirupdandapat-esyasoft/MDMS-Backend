using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Users;

public sealed class UpdateUserRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; set; } = "";

    [Required]
    [RegularExpression(
        @"\A\+?[0-9]{7,15}\z",
        ErrorMessage = "Enter a valid phone number.")]
    public string Phone { get; set; } = "";
}

public sealed class UserStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
}

public sealed record UserWriteResult(
    string Id,
    string Message,
    bool? CredentialsEmailAccepted = null);