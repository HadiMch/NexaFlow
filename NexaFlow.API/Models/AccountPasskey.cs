namespace NexaFlow.API.Models;

public sealed class AccountPasskey
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public byte[] CredentialId { get; set; } = [];
    public byte[] PublicKey { get; set; } = [];
    public uint SignatureCounter { get; set; }
    public Guid AaGuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Transports { get; set; } = "[]";
    public bool BackupEligible { get; set; }
    public bool BackupState { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
