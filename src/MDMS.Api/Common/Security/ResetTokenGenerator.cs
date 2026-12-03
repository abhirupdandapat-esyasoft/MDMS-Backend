using System.Security.Cryptography;
using System.Text;

namespace MDMS.Api.Common.Security;

public static class ResetTokenGenerator
{
    public static string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);

        return Convert.ToHexString(bytes);
    }

    public static string Hash(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(
            token.ToUpperInvariant());

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}