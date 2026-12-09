using MDMS.Worker.Services;

using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandRetryPolicyTests
{
    [Theory]
    [InlineData(0, 3, true)]
    [InlineData(1, 3, true)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, false)]
    [InlineData(4, 3, false)]
    public void CanRetry_RespectsMaximumAttempts(
        int attempts,
        int maximum,
        bool expected)
    {
        var result =
            CommandRetryPolicy.CanRetry(
                attempts,
                maximum);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1, 5, 5)]
    [InlineData(2, 5, 10)]
    [InlineData(3, 5, 20)]
    [InlineData(4, 5, 40)]
    [InlineData(5, 5, 60)]
    public void GetDelay_UsesExponentialBackoff(
        int attempt,
        int baseDelay,
        int expected)
    {
        var delay =
            CommandRetryPolicy.GetDelay(
                attempt,
                baseDelay);

        Assert.Equal(
            TimeSpan.FromSeconds(expected),
            delay);
    }

    [Fact]
    public void Timeout_IsTransient()
    {
        Assert.True(
            CommandRetryPolicy.IsTransient(
                new TimeoutException()));
    }

    [Fact]
    public void InvalidOperation_IsNotTransient()
    {
        Assert.False(
            CommandRetryPolicy.IsTransient(
                new InvalidOperationException()));
    }

    [Fact]
    public void WrappedTimeout_IsTransient()
    {
        var exception =
            new InvalidOperationException(
                "Wrapped failure",
                new TimeoutException());

        Assert.True(
            CommandRetryPolicy.IsTransient(exception));
    }

    [Fact]
    public void FutureLease_IsActive()
    {
        var now = DateTime.UtcNow;

        Assert.True(
            CommandRetryPolicy.HasActiveLease(
                now.AddSeconds(60),
                now));
    }

    [Fact]
    public void ExpiredLease_IsNotActive()
    {
        var now = DateTime.UtcNow;

        Assert.False(
            CommandRetryPolicy.HasActiveLease(
                now.AddSeconds(-1),
                now));
    }

    [Fact]
    public void MissingLease_IsNotActive()
    {
        Assert.False(
            CommandRetryPolicy.HasActiveLease(
                null,
                DateTime.UtcNow));
    }

    [Fact]
    public void LeaseAtCurrentTime_IsExpired()
    {
        var now = DateTime.UtcNow;

        Assert.False(
            CommandRetryPolicy.HasActiveLease(
                now,
                now));
    }
}
