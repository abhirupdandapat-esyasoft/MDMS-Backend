
using MDMS.Api.Common.Billing;
using MDMS.Api.Enums;

using Xunit;

namespace MDMS.Api.Tests.Billing;

public sealed class BillingAutomationPolicyTests
{
    private static readonly DateOnly DueDate =
        new(2026, 12, 12);

    [Fact]
    public void PendingBill_AfterDueDate_AppliesLateFee()
    {
        Assert.True(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Pending,
                DueDate,
                DueDate.AddDays(1),
                null,
                0m));
    }

    [Fact]
    public void PendingBill_OnDueDate_DoesNotApplyLateFee()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Pending,
                DueDate,
                DueDate,
                null,
                0m));
    }

    [Fact]
    public void PendingBill_BeforeDueDate_DoesNotApplyLateFee()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Pending,
                DueDate,
                DueDate.AddDays(-1),
                null,
                0m));
    }

    [Fact]
    public void PaidBill_NeverAppliesLateFee()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Paid,
                DueDate,
                DueDate.AddDays(10),
                null,
                0m));
    }

    [Fact]
    public void OverdueBill_DoesNotApplyFeeAgain()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Overdue,
                DueDate,
                DueDate.AddDays(10),
                DateTime.UtcNow,
                25m));
    }

    [Fact]
    public void ExistingLateFee_PreventsDuplicateFee()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Pending,
                DueDate,
                DueDate.AddDays(1),
                null,
                25m));
    }

    [Fact]
    public void ExistingTimestamp_PreventsDuplicateFee()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldApplyLateFee(
                BillStatus.Pending,
                DueDate,
                DueDate.AddDays(1),
                DateTime.UtcNow,
                0m));
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(3, true)]
    [InlineData(2, true)]
    [InlineData(1, true)]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public void Reminder_RespectsConfiguredWindow(
        int daysBeforeDue,
        bool expected)
    {
        var today = DueDate.AddDays(-daysBeforeDue);

        var result =
            BillingAutomationPolicy.ShouldSendReminder(
                BillStatus.Pending,
                DueDate,
                today,
                3);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void PaidBill_DoesNotReceiveReminder()
    {
        Assert.False(
            BillingAutomationPolicy.ShouldSendReminder(
                BillStatus.Paid,
                DueDate,
                DueDate.AddDays(-2),
                3));
    }

    [Fact]
    public void CompletedMonths_ExcludesCurrentMonth()
    {
        var months =
            BillingAutomationPolicy.GetCompletedMonths(
                new DateOnly(2026, 12, 8),
                3);

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 9, 1),
                new DateOnly(2026, 10, 1),
                new DateOnly(2026, 11, 1)
            },
            months.ToArray());
    }

    [Fact]
    public void CompletedMonths_HandlesYearBoundary()
    {
        var months =
            BillingAutomationPolicy.GetCompletedMonths(
                new DateOnly(2027, 1, 1),
                2);

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 11, 1),
                new DateOnly(2026, 12, 1)
            },
            months.ToArray());
    }

    [Fact]
    public void CompletedMonths_OnFirstDay_IncludesPreviousMonth()
    {
        var months =
            BillingAutomationPolicy.GetCompletedMonths(
                new DateOnly(2026, 12, 1),
                1);

        Assert.Single(months);

        Assert.Equal(
            new DateOnly(2026, 11, 1),
            months[0]);
    }
}
