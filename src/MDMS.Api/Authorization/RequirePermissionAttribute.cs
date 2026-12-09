using Microsoft.AspNetCore.Authorization;

namespace MDMS.Api.Authorization;

[AttributeUsage(
    AttributeTargets.Class |
    AttributeTargets.Method,
    AllowMultiple = true,
    Inherited = true)]
public sealed class RequirePermissionAttribute
    : AuthorizeAttribute
{
    public const string Prefix = "Permission:";

    public RequirePermissionAttribute(
        string permission)
    {
        Policy = Prefix + permission;
    }
}