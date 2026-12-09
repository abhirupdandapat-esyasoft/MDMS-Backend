namespace MDMS.Worker.Models;

public sealed record CommandExecutionResult(
    bool Success,
    string? Result,
    string? ErrorMessage)
{
    public static CommandExecutionResult Succeeded(
        string result)
    {
        return new CommandExecutionResult(
            true,
            result,
            null);
    }

    public static CommandExecutionResult Failed(
        string errorMessage)
    {
        return new CommandExecutionResult(
            false,
            null,
            errorMessage);
    }
}
