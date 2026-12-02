using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Auth;

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = "";

    [Required]
    [StringLength(256)]
    public string Password { get; init; } = "";
}