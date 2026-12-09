using MDMS.Api.Common.Commands;

using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class OutboxRetryPolicyTests
{
    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(3, 20)]
    [InlineData(4, 40)]
    [InlineData(5, 80)]
    [InlineData(6, 160)]
    [InlineData(7, 300)]
    [InlineData(20, 300)]
    public void RetryDelay_IsExponentialAndBounded(
        int attempt,
        int expectedSeconds)
    {
        var delay =
            OutboxRetryPolicy.GetDelay(
                attempt,
                5,
                300);

        Assert.Equal(
            TimeSpan.FromSeconds(expectedSeconds),
            delay);
    }
}
