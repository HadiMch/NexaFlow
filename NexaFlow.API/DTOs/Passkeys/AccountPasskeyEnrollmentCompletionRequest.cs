using Fido2NetLib;
using Fido2NetLib.Objects;

namespace NexaFlow.API.DTOs.Passkeys;

public sealed class AccountPasskeyEnrollmentCompletionRequest
{
    public Guid CeremonyId { get; set; }

    public string Name { get; set; } = string.Empty;

    public AuthenticatorAttestationRawResponse AttestationResponse
        { get; set; } = null!;
}
