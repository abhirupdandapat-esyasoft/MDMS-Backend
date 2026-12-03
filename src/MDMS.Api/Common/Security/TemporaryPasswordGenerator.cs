using System.Security.Cryptography;

namespace MDMS.Api.Common.Security;

public static class TemporaryPasswordGenerator
{
    public static string Generate()
    {
        var randomBytes =
            RandomNumberGenerator.GetBytes(12);

        return "Aa1!" +
            Convert.ToHexString(randomBytes);
    }
}