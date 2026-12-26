using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.AI;

public sealed class AiConversationListRequestDto
{
    [StringLength(160)]
    public string? Search { get; set; }

    [Range(1, 100)]
    public int Limit { get; set; } = 30;

    public DateTime? BeforeUpdatedAt { get; set; }

    public Guid? BeforeId { get; set; }
}
