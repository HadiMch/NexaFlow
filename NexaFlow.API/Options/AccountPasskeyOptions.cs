namespace NexaFlow.API.Options;

public sealed class AccountPasskeyOptions
{
    public const string SectionName = "AccountPasskeys";

    public bool Enabled { get; set; }

    public string ServerDomain { get; set; } = string.Empty;

    public string ServerName { get; set; } = "NexaFlow";

    public string[] Origins { get; set; } = [];

    public int ChallengeLifetimeSeconds { get; set; } = 300;

    public int MaximumPasskeysPerAccount { get; set; } = 10;
}
