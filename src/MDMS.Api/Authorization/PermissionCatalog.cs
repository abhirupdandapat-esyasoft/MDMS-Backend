using MDMS.Api.Enums;

namespace MDMS.Api.Authorization;

public sealed record PermissionDefinition(
    string Key,
    string Label,
    string Category,
    UserRole[] EligibleRoles);

public static class PermissionCatalog
{
    public const string CustomersCreate =
        "customers.create";

    public const string CustomersUpdate =
        "customers.update";

    public const string CustomersStatus =
        "customers.status";

    public const string MetersCreate =
        "meters.create";

    public const string MetersUpdate =
        "meters.update";

    public const string MetersDeactivate =
        "meters.deactivate";

    public const string MetersExport =
        "meters.export";

    public const string ImportsManage =
        "imports.manage";

    public const string AlertsManage =
        "alerts.manage";

    public const string ReportsGenerate =
        "reports.generate";

    public const string ReportsExport =
        "reports.export";

    public const string PaymentsCreate =
        "payments.create";

    public const string ZoneSettingsUpdate =
        "zone.settings.update";

    public const string CommandsCreate =
        "commands.create";

    public const string CommandsView =
        "commands.view";

    public const string CommandsRetry =
        "commands.retry";

    public const string CommandsExport =
        "commands.export";

    public const string BulkCommandsCreate =
        "bulk-commands.create";

    public const string BulkCommandsView =
        "bulk-commands.view";

    public static readonly PermissionDefinition[] All =
    [
        new(
            BulkCommandsCreate,
            "Submit bulk meter commands",
            "Bulk Commands",
            [UserRole.ZoneAdmin]),

        new(
            BulkCommandsView,
            "View bulk meter command history",
            "Bulk Commands",
            [UserRole.ZoneAdmin]),

        new(
            CustomersCreate,
            "Create customers",
            "Customers",
            [UserRole.ZoneAdmin]),

        new(
            CustomersUpdate,
            "Edit customers",
            "Customers",
            [UserRole.ZoneAdmin]),

        new(
            CustomersStatus,
            "Activate or deactivate customers",
            "Customers",
            [UserRole.ZoneAdmin]),

        new(
            MetersCreate,
            "Create meters",
            "Meters",
            [UserRole.ZoneAdmin]),

        new(
            MetersUpdate,
            "Edit meters",
            "Meters",
            [UserRole.ZoneAdmin]),

        new(
            MetersDeactivate,
            "Change meter activation status",
            "Meters",
            [UserRole.ZoneAdmin]),

        new(
            MetersExport,
            "Export meters",
            "Meters",
            [UserRole.ZoneAdmin]),

        new(
            ImportsManage,
            "Preview and commit CSV imports",
            "Imports",
            [UserRole.ZoneAdmin]),

        new(
            AlertsManage,
            "Acknowledge and resolve alerts",
            "Alerts",
            [UserRole.ZoneAdmin]),

        new(
            ReportsGenerate,
            "Generate consumption reports",
            "Reports",
            [UserRole.ZoneAdmin]),

        new(
            ReportsExport,
            "Export consumption reports",
            "Reports",
            [UserRole.ZoneAdmin]),

        new(
            PaymentsCreate,
            "Initiate electricity bill payments",
            "Payments",
            [UserRole.EndUser]),

        new(
            ZoneSettingsUpdate,
            "Update zone settings",
            "Settings",
            [UserRole.ZoneAdmin]),

        new(
            CommandsCreate,
            "Submit bulk meter commands",
            "Meter Commands",
            [UserRole.ZoneAdmin]),

        new(
            CommandsView,
            "View meter command history",
            "Meter Commands",
            [UserRole.ZoneAdmin]),

        new(
            CommandsRetry,
            "Retry failed meter commands",
            "Meter Commands",
            [UserRole.ZoneAdmin]),

        new(
            CommandsExport,
            "Export meter command results",
            "Meter Commands",
            [UserRole.ZoneAdmin])
    ];

    public static PermissionDefinition? Find(
        string key)
    {
        return All.FirstOrDefault(
            x => x.Key == key);
    }

    public static bool IsEligible(
        UserRole role,
        string key)
    {
        return Find(key)?
            .EligibleRoles.Contains(role)
            == true;
    }

    public static UserRole? ParseRole(
        string? role)
    {
        return role switch
        {
            AuthClaims.EndUser =>
                UserRole.EndUser,

            AuthClaims.ZoneAdmin =>
                UserRole.ZoneAdmin,

            AuthClaims.EnterpriseAdmin =>
                UserRole.EnterpriseAdmin,

            _ => null
        };
    }
}
