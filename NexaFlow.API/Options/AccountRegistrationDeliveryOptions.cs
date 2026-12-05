namespace NexaFlow.API.Options;

public sealed class AccountRegistrationDeliveryOptions
{
    public const string SectionName = "AccountRegistrationDelivery";

    public bool Enabled { get; set; }

    public int PollingIntervalSeconds { get; set; } = 10;

    public int MaxAttempts { get; set; } = 5;

    public int InitialRetryDelaySeconds { get; set; } = 30;

    public int MaxRetryDelaySeconds { get; set; } = 1800;

    public int LeaseDurationSeconds { get; set; } = 180;

    public int BatchSize { get; set; } = 10;

    public int TerminalRetentionDays { get; set; } = 30;
}
