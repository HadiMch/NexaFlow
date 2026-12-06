using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Models;

public sealed class WorkspacePurgeAuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkspaceId { get; set; }

    [Required]
    [MaxLength(120)]
    public string WorkspaceName { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string PurgedByUserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string DeletionRequestedByUserId { get; set; } =
        string.Empty;

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public DateTime DeletionRequestedAt { get; set; }

    public DateTime PurgeEligibleAt { get; set; }

    public DateTime PurgedAt { get; set; }
}
