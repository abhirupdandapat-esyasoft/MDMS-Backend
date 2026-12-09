using MDMS.Worker.Models;

using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandExecutionResultTests
{
    [Fact]
    public void Succeeded_ReturnsSuccessfulResult()
    {
        var result =
            CommandExecutionResult.Succeeded(
                "{\"reachable\":true}");

        Assert.True(result.Success);

        Assert.NotNull(result.Result);

        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Failed_ReturnsFailureResult()
    {
        var result =
            CommandExecutionResult.Failed(
                "Meter is inactive.");

        Assert.False(result.Success);

        Assert.Null(result.Result);

        Assert.Equal(
            "Meter is inactive.",
            result.ErrorMessage);
    }

    [Fact]
    public void SuccessfulResult_PreservesPayload()
    {
        const string payload =
            "{\"consumptionKwh\":0.125}";

        var result =
            CommandExecutionResult.Succeeded(
                payload);

        Assert.Equal(
            payload,
            result.Result);
    }

    [Fact]
    public void FailedResult_PreservesError()
    {
        const string error =
            "No stored meter reading is available.";

        var result =
            CommandExecutionResult.Failed(error);

        Assert.Equal(
            error,
            result.ErrorMessage);
    }
}
