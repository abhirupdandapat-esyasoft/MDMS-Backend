namespace MDMS.Api.DTOs.Permissions;

public sealed record PermissionMatrixRow(
    string Key,
    string Label,
    string Category,
    bool? CustomerAllowed,
    bool? ZoneAllowed,
    bool EnterpriseAllowed);

public sealed record PermissionChange(
    string Key,
    bool IsAllowed);

public sealed record UpdatePermissionsRequest(
    string Role,
    List<PermissionChange> Changes);