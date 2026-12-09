using MDMS.Api.Common.Commands;
using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandHubGroupsTests
{
    [Fact]
    public void Request_ReturnsExpectedGroupName() =>
        Assert.Equal("commands:request:request-001", CommandHubGroups.Request("request-001"));

    [Fact]
    public void DifferentRequests_HaveDifferentGroups() =>
        Assert.NotEqual(CommandHubGroups.Request("request-001"), CommandHubGroups.Request("request-002"));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void EmptyRequest_ThrowsException(string requestId) =>
        Assert.Throws<ArgumentException>(() => CommandHubGroups.Request(requestId));
}
