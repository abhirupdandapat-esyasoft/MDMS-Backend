using MDMS.Api.Configuration;
using MDMS.Api.Enums;

namespace MDMS.Api.Common.Alerts;

public static class AlertRuleEvaluator
{
    public static IReadOnlyList<AlertRuleMatch> Evaluate(
        MeterAlertEvaluationInput input,
        AlertEngineOptions options)
    {
        var matches = new List<AlertRuleMatch>();

        if (!input.IsActive)
        {
            return matches;
        }

        var lastActivity =
            input.LastReadingAt
            ?? input.InstalledAt;

        var inactivityDays = Math.Max(
            0m,
            (decimal)(
                input.EvaluationTime - lastActivity
            ).TotalDays);

        var isInactive =
            input.InactiveMeterDays > 0
            && inactivityDays >= input.InactiveMeterDays;

        if (isInactive)
        {
            matches.Add(new AlertRuleMatch(
                AlertRuleKeys.InactiveMeter,
                "Inactive Meter",
                "Inactive meter detected",
                $"Meter {input.MeterNumber} has not " +
                $"reported a reading for " +
                $"{inactivityDays:F2} days.",
                AlertSeverity.Critical,
                inactivityDays,
                input.InactiveMeterDays));
        }

        if (input.HighConsumptionThreshold > 0
            && input.ConsumptionKwh >
                input.HighConsumptionThreshold)
        {
            var criticalThreshold =
                input.HighConsumptionThreshold
                * options.CriticalConsumptionMultiplier;

            var severity =
                input.ConsumptionKwh >= criticalThreshold
                    ? AlertSeverity.Critical
                    : AlertSeverity.High;

            matches.Add(new AlertRuleMatch(
                AlertRuleKeys.HighConsumption,
                "High Consumption",
                "High electricity consumption",
                $"Meter {input.MeterNumber} consumed " +
                $"{input.ConsumptionKwh:F4} kWh during " +
                $"the last {options.ConsumptionWindowHours} hours, " +
                $"exceeding the configured threshold of " +
                $"{input.HighConsumptionThreshold:F4} kWh.",
                severity,
                input.ConsumptionKwh,
                input.HighConsumptionThreshold));
        }

        if (!isInactive
            && input.HasSufficientHistory
            && input.LowConsumptionThreshold > 0
            && input.ConsumptionKwh <
                input.LowConsumptionThreshold)
        {
            matches.Add(new AlertRuleMatch(
                AlertRuleKeys.LowConsumption,
                "Low Consumption",
                "Low electricity consumption",
                $"Meter {input.MeterNumber} consumed only " +
                $"{input.ConsumptionKwh:F4} kWh during " +
                $"the last {options.ConsumptionWindowHours} hours. " +
                $"The configured minimum is " +
                $"{input.LowConsumptionThreshold:F4} kWh.",
                AlertSeverity.Warning,
                input.ConsumptionKwh,
                input.LowConsumptionThreshold));
        }

        if (input.AbnormalReadingFrequency > 0
            && input.RecentReadingCount >
                input.AbnormalReadingFrequency)
        {
            matches.Add(new AlertRuleMatch(
                AlertRuleKeys.AbnormalReadingFrequency,
                "Abnormal Reading Frequency",
                "Abnormal meter reading frequency",
                $"Meter {input.MeterNumber} reported " +
                $"{input.RecentReadingCount} readings within " +
                $"{options.FrequencyWindowSeconds} seconds. " +
                $"The configured maximum is " +
                $"{input.AbnormalReadingFrequency}.",
                AlertSeverity.High,
                input.RecentReadingCount,
                input.AbnormalReadingFrequency));
        }

        return matches;
    }
}