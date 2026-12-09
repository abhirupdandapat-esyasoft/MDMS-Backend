namespace MDMS.Worker.Models;

public enum CommandDeliveryOutcome
{
    Completed,

    AlreadyCompleted,

    InvalidMessage,

    Retry,

    LeaseBusy
}
