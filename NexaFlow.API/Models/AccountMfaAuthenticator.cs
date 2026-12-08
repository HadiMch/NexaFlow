namespace NexaFlow.API.Models;

public sealed class AccountMfaAuthenticator
{
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public string ProtectedKey { get; set; } = string.Empty;

    public string EnrollmentSecurityStamp { get; set; } = string.Empty;

    public Guid EnrollmentSessionId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime EnrollmentExpiresAt { get; set; }

    public DateTime? EnabledAt { get; set; }

    public long? LastAcceptedTimeStep { get; set; }
}
