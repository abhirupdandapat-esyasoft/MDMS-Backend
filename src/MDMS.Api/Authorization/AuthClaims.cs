using MDMS.Api.Enums;

namespace MDMS.Api.Authorization;

public static class AuthClaims
{
    public const string UserId = "sub";

    public const string Name = "name";

    public const string Email = "email";

    public const string Role = "role";

    public const string ZoneId = "zoneId";

    public const string SessionId = "sid";

    public const string EndUser = "user";

    public const string ZoneAdmin = "zone";

    public const string EnterpriseAdmin = "enterprise";

    public static string RoleName(UserRole role)
    {
        return role switch
        {
            UserRole.EndUser => EndUser,

            UserRole.ZoneAdmin => ZoneAdmin,

            UserRole.EnterpriseAdmin => EnterpriseAdmin,

            _ => throw new InvalidOperationException(
                "Unsupported user role.")
        };
    }
}