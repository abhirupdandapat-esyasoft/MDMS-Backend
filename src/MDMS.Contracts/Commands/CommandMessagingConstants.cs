namespace MDMS.Contracts.Commands;

public static class CommandMessagingConstants
{
    public const string Exchange =
        "mdms.commands.exchange";

    public const string Queue =
        "mdms.meter.commands";

    public const string RoutingKey =
        "meter.command.execute";

    public const string DeadLetterExchange =
        "mdms.commands.dead-letter.exchange";

    public const string DeadLetterQueue =
        "mdms.meter.commands.dead-letter";

    public const string DeadLetterRoutingKey =
        "meter.command.failed";

    public const int CurrentSchemaVersion = 1;
}
