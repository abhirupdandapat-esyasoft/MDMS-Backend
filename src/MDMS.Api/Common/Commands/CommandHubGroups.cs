namespace MDMS.Api.Common.Commands;

public static class CommandHubGroups
{
    public static string Request(string requestId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        return $"commands:request:{requestId}";
    }
}
