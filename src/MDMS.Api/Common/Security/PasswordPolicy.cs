using System.Text.RegularExpressions;
using MDMS.Api.Common.Exceptions;

namespace MDMS.Api.Common.Security;

public static class PasswordPolicy
{
    public static void Validate(string password)
    {
        if (string.IsNullOrWhiteSpace(password)
            || password.Length < 8
            || password.Length > 128)
        {
            throw new RequestValidationException(
                "Password must contain 8 to 128 characters.");
        }

        if (!Regex.IsMatch(password, "[A-Z]"))
        {
            throw new RequestValidationException(
                "Include at least one uppercase letter.");
        }

        if (!Regex.IsMatch(password, "[a-z]"))
        {
            throw new RequestValidationException(
                "Include at least one lowercase letter.");
        }

        if (!Regex.IsMatch(password, "[0-9]"))
        {
            throw new RequestValidationException(
                "Include at least one number.");
        }

        if (!Regex.IsMatch(password, @"[^A-Za-z0-9\s]"))
        {
            throw new RequestValidationException(
                "Include at least one special character.");
        }
    }
}