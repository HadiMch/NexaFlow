using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Models;

public sealed class WorkspaceOwnershipTransfer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkspaceId { get; set; }

    public Workspace Workspace { get; set; } = null!;

    [Required]
    [MaxLength(450)]
    public string RequestedByUserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string RecipientUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? AcceptedAt { get; set; }

    public DateTime? DeclinedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    [ConcurrencyCheck]
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
