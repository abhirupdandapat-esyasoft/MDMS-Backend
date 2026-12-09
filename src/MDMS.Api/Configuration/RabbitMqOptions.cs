namespace MDMS.Api.Configuration;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public bool Enabled { get; set; }

    public string HostName { get; set; } =
        "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } =
        "mdms";

    public string Password { get; set; } =
        string.Empty;

    public string VirtualHost { get; set; } =
        "/";

    public string ClientProvidedName { get; set; } =
        "MDMS.Api";

    public int ConnectionTimeoutSeconds { get; set; } =
        10;

    public int PublishTimeoutSeconds { get; set; } =
        15;

    public int NetworkRecoveryIntervalSeconds
        { get; set; } = 5;

    public int RequestedHeartbeatSeconds
        { get; set; } = 30;

    public ushort PrefetchCount { get; set; } = 10;
}
