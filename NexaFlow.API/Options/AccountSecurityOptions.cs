namespace NexaFlow.API.Options;

public sealed class AccountSecurityOptions
{
    public const string SectionName = "AccountSecurity";

    public string FrontendBaseUrl { get; set; } = string.Empty;

    public int EmailChangeExpirationMinutes { get; set; } = 30;

    public int PasswordResetExpirationMinutes { get; set; } = 15;

    public int PasswordResetCooldownMinutes { get; set; } = 2;

    public bool PasswordResetEnabled { get; set; } = false;
}