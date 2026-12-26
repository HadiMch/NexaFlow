namespace NexaFlow.API.Models;

public sealed class AccountPasskeyCeremony
{
    public Guid Id { get; set; }
    public string? UserId { get; set; }
    public Guid? SessionId { get; set; }
    public AccountPasskeyCeremonyPurpose Purpose { get; set; }
    public bool RememberMe { get; set; }
    public string OptionsJson { get; set; } = string.Empty;
    public string ChallengeHash { get; set; } = string.Empty;
    public string? SecurityStamp { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}
