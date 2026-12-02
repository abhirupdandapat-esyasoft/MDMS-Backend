namespace MDMS.Api.Authorization;

public sealed record JwtOptions(
    string Issuer,
    string Audience,
    byte[] SigningKey,
    int AccessTokenMinutes)
{
    public static JwtOptions Load(
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Jwt");

        var issuer = section["Issuer"];

        var audience = section["Audience"];

        var key = section["Key"];

        var minutes = section.GetValue<int>(
            "AccessTokenMinutes");

        if (string.IsNullOrWhiteSpace(issuer))
        {
            throw new InvalidOperationException(
                "Jwt:Issuer is missing.");
        }

        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException(
                "Jwt:Audience is missing.");
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing.");
        }

        byte[] keyBytes;

        try
        {
            keyBytes = Convert.FromBase64String(key);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be a valid Base64 string.");
        }

        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT signing key must contain at least 32 bytes.");
        }

        if (minutes < 1 || minutes > 1440)
        {
            throw new InvalidOperationException(
                "Invalid JWT access token duration.");
        }

        return new JwtOptions(
            issuer,
            audience,
            keyBytes,
            minutes);
    }
}