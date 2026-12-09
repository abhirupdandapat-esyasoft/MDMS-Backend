using Microsoft.AspNetCore.Authorization;

namespace MDMS.Api.Authorization;

public sealed record PermissionRequirement(
    string Permission)
    : IAuthorizationRequirement;