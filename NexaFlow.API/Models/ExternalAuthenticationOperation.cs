using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Models;

public sealed class ExternalAuthenticationOperation
{
    public Guid Id { get; set; }

    public string Provider { get; set; } = string.Empty;

    public ExternalAuthenticationPurpose Purpose { get; set; }

    public string StateHash { get; set; } = string.Empty;

    public string BrowserBindingHash { get; set; } = string.Empty;

    public string? UserId { get; set; }

    public Guid? SessionId { get; set; }

    public string? SecurityStamp { get; set; }

    public bool RememberMe { get; set; }

    public string ReturnPath { get; set; } = "/";

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }
}
