namespace NexaFlow.API.DTOs.Mfa;

public sealed class AccountMfaStatusResponse
{
    public bool Available { get; init; }

    public bool Enabled { get; init; }

    public bool EnrollmentPending { get; init; }

    public DateTime? EnabledAt { get; init; }

    public int RemainingRecoveryCodes { get; init; }
}
