namespace NexaFlow.API.Models;

public sealed class AccountMfaChallenge
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;

    public string SecurityStamp { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public bool RememberMe { get; set; }

    public int FailedAttempts { get; set; }

    public DateTime? ConsumedAt { get; set; }

    public DateTime? CancelledAt { get; set; }
}
