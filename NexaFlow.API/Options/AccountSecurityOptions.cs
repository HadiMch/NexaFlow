namespace NexaFlow.API.Options;

public sealed class AccountSecurityOptions
{
    public const string SectionName = "AccountSecurity";

    public string FrontendBaseUrl { get; set; } = string.Empty;

    public int EmailChangeExpirationMinutes { get; set; } = 30;
}