namespace MDMS.Contracts.Commands;

public enum BulkCommandStatus
{
    Pending = 1,

    Processing = 2,

    Succeeded = 3,

    PartiallySucceeded = 4,

    Failed = 5
}
