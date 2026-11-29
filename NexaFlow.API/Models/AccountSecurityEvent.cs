namespace NexaFlow.API.Models;

public sealed class AccountSecurityEvent
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public AccountSecurityEventType Type { get; set; }

    public DateTime OccurredAt { get; set; }

    public DateTimeOffset? LockoutEnd { get; set; }

    public Guid? SessionId { get; set; }

    public string? UserAgent { get; set; }

    public int? AffectedSessionCount { get; set; }
}
