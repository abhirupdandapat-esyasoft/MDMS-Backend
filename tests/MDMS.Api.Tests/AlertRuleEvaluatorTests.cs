using MDMS.Api.Common.Alerts;
using MDMS.Api.Configuration;
using MDMS.Api.Enums;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class AlertRuleEvaluatorTests
{
    private static readonly DateTime Now =
        new(
            2026,
            12,
            9,
            10,
            0,
            0,
            DateTimeKind.Utc);

    private static AlertEngineOptions Options =>
        new()
        {
            ConsumptionWindowHours = 24,

            MinimumHistoryHours = 20,

            FrequencyWindowSeconds = 15,

            CriticalConsumptionMultiplier = 2m
        };

    private static MeterAlertEvaluationInput
        CreateInput()
    {
        return new MeterAlertEvaluationInput(
            "MTR-001",
            true,
            Now.AddDays(-30),
            Now.AddSeconds(-10),
            Now,
            100m,
            true,
            1,
            500m,
            10m,
            3,
            7);
    }

    [Fact]
    public void NormalMeter_ReturnsNoAlerts()
    {
        var result = AlertRuleEvaluator.Evaluate(
            CreateInput(),
            Options);

        Assert.Empty(result);
    }

    [Fact]
    public void HighConsumption_CreatesHighAlert()
    {
        var input = CreateInput() with
        {
            ConsumptionKwh = 650m
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertRuleKeys.HighConsumption,
            alert.RuleKey);

        Assert.Equal(
            AlertSeverity.High,
            alert.Severity);
    }

    [Fact]
    public void ExtremeConsumption_CreatesCriticalAlert()
    {
        var input = CreateInput() with
        {
            ConsumptionKwh = 1200m
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertSeverity.Critical,
            alert.Severity);
    }

    [Fact]
    public void ExactHighThreshold_ReturnsNoAlert()
    {
        var input = CreateInput() with
        {
            ConsumptionKwh = 500m
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        Assert.Empty(result);
    }

    [Fact]
    public void LowConsumption_CreatesWarningAlert()
    {
        var input = CreateInput() with
        {
            ConsumptionKwh = 5m
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertRuleKeys.LowConsumption,
            alert.RuleKey);

        Assert.Equal(
            AlertSeverity.Warning,
            alert.Severity);
    }

    [Fact]
    public void LowConsumptionWithoutHistory_IsIgnored()
    {
        var input = CreateInput() with
        {
            ConsumptionKwh = 1m,

            HasSufficientHistory = false
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        Assert.Empty(result);
    }

    [Fact]
    public void AbnormalFrequency_CreatesAlert()
    {
        var input = CreateInput() with
        {
            RecentReadingCount = 6
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertRuleKeys.AbnormalReadingFrequency,
            alert.RuleKey);
    }

    [Fact]
    public void ExactFrequencyThreshold_IsAllowed()
    {
        var input = CreateInput() with
        {
            RecentReadingCount = 3
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        Assert.Empty(result);
    }

    [Fact]
    public void InactiveMeter_CreatesCriticalAlert()
    {
        var input = CreateInput() with
        {
            LastReadingAt = Now.AddDays(-8),

            RecentReadingCount = 0
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertRuleKeys.InactiveMeter,
            alert.RuleKey);

        Assert.Equal(
            AlertSeverity.Critical,
            alert.Severity);
    }

    [Fact]
    public void DeactivatedMeter_ReturnsNoAlerts()
    {
        var input = CreateInput() with
        {
            IsActive = false,

            ConsumptionKwh = 5000m,

            RecentReadingCount = 20,

            LastReadingAt = Now.AddDays(-30)
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        Assert.Empty(result);
    }

    [Fact]
    public void MeterWithoutReadings_UsesInstallationDate()
    {
        var input = CreateInput() with
        {
            LastReadingAt = null,

            InstalledAt = Now.AddDays(-10),

            RecentReadingCount = 0,

            ConsumptionKwh = 0m,

            HasSufficientHistory = false
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertRuleKeys.InactiveMeter,
            alert.RuleKey);
    }

    [Fact]
    public void InactiveMeter_DoesNotCreateLowConsumptionAlert()
    {
        var input = CreateInput() with
        {
            LastReadingAt = Now.AddDays(-8),

            ConsumptionKwh = 0m,

            RecentReadingCount = 0
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        var alert = Assert.Single(result);

        Assert.Equal(
            AlertRuleKeys.InactiveMeter,
            alert.RuleKey);
    }

    [Fact]
    public void MultipleRules_CanTriggerSimultaneously()
    {
        var input = CreateInput() with
        {
            ConsumptionKwh = 700m,

            RecentReadingCount = 10
        };

        var result = AlertRuleEvaluator.Evaluate(
            input,
            Options);

        Assert.Equal(2, result.Count);

        Assert.Contains(
            result,
            x => x.RuleKey ==
                AlertRuleKeys.HighConsumption);

        Assert.Contains(
            result,
            x => x.RuleKey ==
                AlertRuleKeys.AbnormalReadingFrequency);
    }
}