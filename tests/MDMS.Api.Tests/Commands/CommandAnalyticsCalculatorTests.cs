using MDMS.Api.Common.Commands;
using MDMS.Api.Models;
using MDMS.Contracts.Commands;
using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandAnalyticsCalculatorTests
{
    [Theory]
    [InlineData(5, 10, 50)]
    [InlineData(3, 4, 75)]
    [InlineData(1, 3, 33.33)]
    [InlineData(0, 10, 0)]
    [InlineData(0, 0, 0)]
    [InlineData(10, 10, 100)]
    public void Percentage_IsCorrect(int numerator, int denominator, double expected) =>
        Assert.Equal((decimal)expected, CommandAnalyticsCalculator.Percentage(numerator, denominator));

    [Fact]
    public void Calculate_EmptyCommands_ReturnsZero()
    {
        var result = CommandAnalyticsCalculator.Calculate("request-001", Array.Empty<MeterCommand>());
        Assert.Equal(0, result.TotalCommands);
        Assert.Equal(0m, result.SuccessRate);
        Assert.Equal(0m, result.FailureRate);
        Assert.Equal(0m, result.CompletionRate);
    }

    [Fact]
    public void Calculate_MixedStatuses_ReturnsCorrectRates()
    {
        var commands = new List<MeterCommand>
        {
            new() { Status = MeterCommandStatus.Succeeded, AttemptCount = 1 },
            new() { Status = MeterCommandStatus.Succeeded, AttemptCount = 2 },
            new() { Status = MeterCommandStatus.Failed, AttemptCount = 3 },
            new() { Status = MeterCommandStatus.Queued }
        };
        var result = CommandAnalyticsCalculator.Calculate("request-001", commands);
        Assert.Equal(4, result.TotalCommands);
        Assert.Equal(3, result.Completed);
        Assert.Equal(2, result.Succeeded);
        Assert.Equal(1, result.Failed);
        Assert.Equal(1, result.Queued);
        Assert.Equal(66.67m, result.SuccessRate);
        Assert.Equal(33.33m, result.FailureRate);
        Assert.Equal(75m, result.CompletionRate);
        Assert.Equal(6, result.TotalAttempts);
        Assert.Equal(2, result.RetriedCommands);
    }

    [Fact]
    public void Calculate_Durations_ReturnsAverageAndMaximum()
    {
        var now = DateTime.UtcNow;
        var commands = new List<MeterCommand>
        {
            new() { Status = MeterCommandStatus.Succeeded, StartedAt = now, CompletedAt = now.AddSeconds(1) },
            new() { Status = MeterCommandStatus.Succeeded, StartedAt = now, CompletedAt = now.AddSeconds(3) }
        };
        var result = CommandAnalyticsCalculator.Calculate("request-001", commands);
        Assert.Equal(2000d, result.AverageExecutionMilliseconds);
        Assert.Equal(3000d, result.MaximumExecutionMilliseconds);
    }
}
