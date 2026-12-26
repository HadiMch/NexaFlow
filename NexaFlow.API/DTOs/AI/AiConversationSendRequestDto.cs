using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.AI;

public sealed class AiConversationSendRequestDto
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Message { get; set; } = string.Empty;

    public Guid RequestId { get; set; }

    public bool IncludeBusinessContext { get; set; } = false;
}
