using MDMS.Api.Enums;

namespace MDMS.Api.Common.Billing;

public static class BillingAutomationPolicy
{
    public static bool ShouldApplyLateFee(
        BillStatus status,
        DateOnly dueDate,
        DateOnly today,
        DateTime? lateFeeAppliedAt,
        decimal existingLateFee)
    {
        return status == BillStatus.Pending
            && today > dueDate
            && lateFeeAppliedAt is null
            && existingLateFee == 0m;
    }

    public static bool ShouldSendReminder(
        BillStatus status,
        DateOnly dueDate,
        DateOnly today,
        int reminderDays)
    {
        var remainingDays =
            dueDate.DayNumber - today.DayNumber;

        return status == BillStatus.Pending
            && remainingDays >= 0
            && remainingDays <= reminderDays;
    }

    public static IReadOnlyList<DateOnly>
        GetCompletedMonths(
            DateOnly today,
            int count)
    {
        var currentMonth = new DateOnly(
            today.Year,
            today.Month,
            1);

        return Enumerable
            .Range(1, count)
            .Select(x => currentMonth.AddMonths(-x))
            .OrderBy(x => x)
            .ToArray();
    }
}