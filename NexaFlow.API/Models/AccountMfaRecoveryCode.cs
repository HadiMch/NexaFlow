namespace NexaFlow.API.Models;

public sealed class AccountMfaRecoveryCode
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ConsumedAt { get; set; }
}
