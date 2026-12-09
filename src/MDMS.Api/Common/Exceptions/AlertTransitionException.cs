namespace MDMS.Api.Common.Exceptions;

public sealed class AlertTransitionException : Exception
{
    public AlertTransitionException(string message)
        : base(message)
    {
    }
}