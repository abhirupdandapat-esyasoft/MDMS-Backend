using MDMS.Api.Common.Notifications;
using MDMS.Api.Enums;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class NotificationDispatchPolicyTests
{
    [Theory]
    [InlineData(NotificationType.Bill, true)]
    [InlineData(NotificationType.BillGenerated, true)]
    [InlineData(NotificationType.PaymentDue, true)]
    [InlineData(NotificationType.PaymentReceived, true)]
    [InlineData(NotificationType.Alert, true)]
    [InlineData(NotificationType.HighConsumption, true)]
    [InlineData(NotificationType.Maintenance, true)]
    [InlineData(NotificationType.General, false)]
    [InlineData(NotificationType.Account, false)]
    public void SupportedTypes_AreCorrect(
        NotificationType type,
        bool expected)
    {
        Assert.Equal(
            expected,
            NotificationDispatchPolicy
                .IsSupported(type));
    }

    [Theory]
    [InlineData(true, true, true, true, true, true)]
    [InlineData(false, true, true, true, true, false)]
    [InlineData(true, false, true, true, true, false)]
    [InlineData(true, true, false, true, true, false)]
    [InlineData(true, true, true, false, true, false)]
    [InlineData(true, true, true, true, false, false)]
    public void Delivery_RespectsAllPreferences(
        bool user,
        bool enterprise,
        bool zone,
        bool accountActive,
        bool zoneActive,
        bool expected)
    {
        var actual =
            NotificationDispatchPolicy.CanDeliver(
                user,
                enterprise,
                zone,
                accountActive,
                zoneActive);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(
        "customer@example.com",
        "customer@example.com",
        true)]
    [InlineData(
        "CUSTOMER@example.com",
        "customer@example.com",
        true)]
    [InlineData(
        "another@example.com",
        "customer@example.com",
        false)]
    [InlineData(
        "customer@example.com",
        "",
        false)]
    [InlineData(
        null,
        "customer@example.com",
        false)]
    public void ApprovedEmail_IsValidated(
        string? recipient,
        string? approved,
        bool expected)
    {
        Assert.Equal(
            expected,
            NotificationDispatchPolicy.IsApprovedEmail(
                recipient,
                approved));
    }
}