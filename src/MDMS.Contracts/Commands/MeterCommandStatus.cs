namespace MDMS.Contracts.Commands;

public enum MeterCommandStatus
{
    Pending = 1,

    Queued = 2,

    Processing = 3,

    Succeeded = 4,

    Failed = 5
}
