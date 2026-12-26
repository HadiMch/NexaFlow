using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.AI;

public sealed class RenameAiConversationRequestDto
{
    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;
}
