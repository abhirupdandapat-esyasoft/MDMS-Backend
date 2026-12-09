using MDMS.Api.Authorization;
using MDMS.Api.Enums;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class PermissionCatalogTests
{
    [Fact]
    public void PermissionKeys_AreUnique()
    {
        var keys = PermissionCatalog.All
            .Select(x => x.Key)
            .ToArray();

        Assert.Equal(
            keys.Length,
            keys.Distinct().Count());
    }

    [Fact]
    public void ZoneAdmin_CanBeGrantedMeterCreation()
    {
        Assert.True(
            PermissionCatalog.IsEligible(
                UserRole.ZoneAdmin,
                PermissionCatalog.MetersCreate));
    }

    [Fact]
    public void Customer_CannotBeGrantedMeterCreation()
    {
        Assert.False(
            PermissionCatalog.IsEligible(
                UserRole.EndUser,
                PermissionCatalog.MetersCreate));
    }

    [Fact]
    public void Customer_CanBeGrantedPaymentCreation()
    {
        Assert.True(
            PermissionCatalog.IsEligible(
                UserRole.EndUser,
                PermissionCatalog.PaymentsCreate));
    }

    [Fact]
    public void ZoneAdmin_CannotBeGrantedCustomerPayment()
    {
        Assert.False(
            PermissionCatalog.IsEligible(
                UserRole.ZoneAdmin,
                PermissionCatalog.PaymentsCreate));
    }

    [Fact]
    public void UnknownPermission_IsRejected()
    {
        Assert.False(
            PermissionCatalog.IsEligible(
                UserRole.ZoneAdmin,
                "unknown.permission"));
    }

    [Fact]
    public void UnknownRole_IsRejected()
    {
        Assert.Null(
            PermissionCatalog.ParseRole(
                "unknown"));
    }

    [Fact]
    public void CustomerClaim_IsMappedCorrectly()
    {
        Assert.Equal(
            UserRole.EndUser,
            PermissionCatalog.ParseRole(
                "user"));
    }

    [Fact]
    public void ZoneClaim_IsMappedCorrectly()
    {
        Assert.Equal(
            UserRole.ZoneAdmin,
            PermissionCatalog.ParseRole(
                "zone"));
    }

    [Fact]
    public void EnterpriseClaim_IsMappedCorrectly()
    {
        Assert.Equal(
            UserRole.EnterpriseAdmin,
            PermissionCatalog.ParseRole(
                "enterprise"));
    }

    [Fact]
    public void PermissionAttribute_UsesCorrectPolicy()
    {
        var attribute =
            new RequirePermissionAttribute(
                PermissionCatalog.MetersUpdate);

        Assert.Equal(
            "Permission:meters.update",
            attribute.Policy);
    }

    [Theory]
    [InlineData(PermissionCatalog.CommandsCreate)]
    [InlineData(PermissionCatalog.CommandsView)]
    [InlineData(PermissionCatalog.CommandsRetry)]
    [InlineData(PermissionCatalog.CommandsExport)]
    public void ZoneAdmin_IsEligibleForCommandPermission(
        string permission)
    {
        Assert.True(
            PermissionCatalog.IsEligible(
                UserRole.ZoneAdmin,
                permission));
    }

    [Theory]
    [InlineData(PermissionCatalog.CommandsCreate)]
    [InlineData(PermissionCatalog.CommandsView)]
    [InlineData(PermissionCatalog.CommandsRetry)]
    [InlineData(PermissionCatalog.CommandsExport)]
    public void Customer_IsNotEligibleForCommandPermission(
        string permission)
    {
        Assert.False(
            PermissionCatalog.IsEligible(
                UserRole.EndUser,
                permission));
    }
}
