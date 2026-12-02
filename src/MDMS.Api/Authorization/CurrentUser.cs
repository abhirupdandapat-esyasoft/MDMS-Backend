namespace MDMS.Api.Authorization;

public sealed record CurrentUser(
    string UserId,
    string Role,
    string? ZoneId)
{
    public bool IsCustomer =>
        Role == AuthClaims.EndUser;

    public bool IsZoneAdmin =>
        Role == AuthClaims.ZoneAdmin;

    public bool IsEnterpriseAdmin =>
        Role == AuthClaims.EnterpriseAdmin;
}