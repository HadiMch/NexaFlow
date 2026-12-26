using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace NexaFlow.API.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [MaxLength(100)]
    public string? DisplayName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid? PreferredWorkspaceId { get; set; }

    public Guid? ProfilePhotoId { get; set; }

    public DateTime? ProfilePhotoUpdatedAt { get; set; }
}