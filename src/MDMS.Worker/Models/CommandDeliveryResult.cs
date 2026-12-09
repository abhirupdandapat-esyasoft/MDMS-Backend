namespace MDMS.Worker.Models;

public sealed record CommandDeliveryResult(
    CommandDeliveryOutcome Outcome,
    int AttemptCount = 0,
    int RetryAfterSeconds = 0);
