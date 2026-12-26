using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Options;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; }

    public const string SmtpTransport = "Smtp";
    public const string GmailApiTransport = "GmailApi";

    public string Transport { get; set; } = SmtpTransport;

    public string GmailClientId { get; set; } = string.Empty;
    public string GmailClientSecret { get; set; } = string.Empty;
    public string GmailRefreshToken { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    [MaxLength(255)]
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(254)]
    public string FromAddress { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FromName { get; set; } = "NexaFlow";

    [Range(5, 120)]
    public int TimeoutSeconds { get; set; } = 30;
}
