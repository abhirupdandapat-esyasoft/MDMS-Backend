using MDMS.Api.Hubs;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class MeterHubGroupsTests
{
    [Fact]
    public void EnterpriseGroup_HasExpectedName()
    {
        Assert.Equal(
            "meters:enterprise",
            MeterHubGroups.Enterprise);
    }

    [Fact]
    public void ZoneGroup_ContainsZoneId()
    {
        var result =
            MeterHubGroups.Zone("zone-1");

        Assert.Equal(
            "meters:zone:zone-1",
            result);
    }

    [Fact]
    public void DifferentZones_HaveDifferentGroups()
    {
        var first =
            MeterHubGroups.Zone("zone-1");

        var second =
            MeterHubGroups.Zone("zone-2");

        Assert.NotEqual(
            first,
            second);
    }

    [Fact]
    public void CustomerGroup_ContainsZoneAndUser()
    {
        var result =
            MeterHubGroups.Customer(
                "zone-1",
                "user-1");

        Assert.Equal(
            "meters:customer:zone-1:user-1",
            result);
    }

    [Fact]
    public void DifferentCustomers_HaveDifferentGroups()
    {
        var first =
            MeterHubGroups.Customer(
                "zone-1",
                "user-1");

        var second =
            MeterHubGroups.Customer(
                "zone-1",
                "user-2");

        Assert.NotEqual(
            first,
            second);
    }

    [Fact]
    public void SameCustomerInDifferentZones_HasDifferentGroups()
    {
        var first =
            MeterHubGroups.Customer(
                "zone-1",
                "user-1");

        var second =
            MeterHubGroups.Customer(
                "zone-2",
                "user-1");

        Assert.NotEqual(
            first,
            second);
    }

    [Fact]
    public void ZoneGroup_RejectsEmptyZone()
    {
        Assert.Throws<ArgumentException>(
            () => MeterHubGroups.Zone(""));
    }

    [Fact]
    public void CustomerGroup_RejectsEmptyUser()
    {
        Assert.Throws<ArgumentException>(
            () => MeterHubGroups.Customer(
                "zone-1",
                ""));
    }

    [Fact]
    public void CustomerGroup_EncodesSeparators()
    {
        var first =
            MeterHubGroups.Customer(
                "a:b",
                "c");

        var second =
            MeterHubGroups.Customer(
                "a",
                "b:c");

        Assert.NotEqual(
            first,
            second);
    }
}