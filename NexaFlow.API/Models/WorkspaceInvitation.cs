using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Models;

public sealed class WorkspaceInvitation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkspaceId { get; set; }

    public Workspace Workspace { get; set; } = null!;

    [Required]
    [MaxLength(450)]
    public string InvitedByUserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(254)]
    public string RecipientEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string NormalizedRecipientEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? AcceptedAt { get; set; }

    public DateTime? DeclinedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    [MaxLength(450)]
    public string? AcceptedByUserId { get; set; }

    [ConcurrencyCheck]
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
