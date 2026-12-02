namespace MDMS.Api.Authorization;

public static class AuthPolicies
{
    public const string CustomerOnly =
        "CustomerOnly";

    public const string ZoneAdminOnly =
        "ZoneAdminOnly";

    public const string EnterpriseOnly =
        "EnterpriseOnly";

    public const string Administrator =
        "Administrator";
}