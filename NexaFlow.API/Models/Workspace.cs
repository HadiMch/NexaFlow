
using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Models;

public class Workspace
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkspaceMembership> Members { get; set; }
        = new List<WorkspaceMembership>();
}
