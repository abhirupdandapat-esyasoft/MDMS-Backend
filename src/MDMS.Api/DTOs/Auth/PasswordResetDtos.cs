using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Auth;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    public bool UseRazorPages { get; set; }
}

public sealed class ResetPasswordRequest
{
    [Required]
    [RegularExpression(
        @"\A[A-Fa-f0-9]{64}\z",
        ErrorMessage = "Invalid password reset token.")]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(
        128,
        MinimumLength = 8,
        ErrorMessage = "Password must contain 8 to 128 characters.")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare(
        nameof(Password),
        ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}