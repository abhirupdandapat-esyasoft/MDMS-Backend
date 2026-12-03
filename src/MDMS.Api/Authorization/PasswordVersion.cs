using System.Security.Cryptography;
using System.Text;

namespace MDMS.Api.Authorization;

public static class PasswordVersion
{
    public const string ClaimType = "pwdv";

    public static string Create(string passwordHash)
    {
        var bytes = Encoding.UTF8.GetBytes(passwordHash);

        return Convert.ToHexString(
            SHA256.HashData(bytes));
    }
}