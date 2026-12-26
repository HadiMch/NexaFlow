namespace NexaFlow.API.Options;

public sealed class AccountRegistrationOptions
{
    public const string SectionName = "AccountRegistration";

    public bool Enabled { get; set; }

    public bool CleanupEnabled { get; set; }


    public int VerificationExpirationMinutes { get; set; } = 30;

    public int ResendCooldownMinutes { get; set; } = 5;

    public int UnverifiedAccountRetentionHours { get; set; } = 72;
}
