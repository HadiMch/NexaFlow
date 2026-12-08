using Fido2NetLib;

namespace NexaFlow.API.DTOs.Passkeys;

public sealed class AccountPasskeyAuthenticationRequest
{
    public Guid CeremonyId { get; set; }

    public AuthenticatorAssertionRawResponse AssertionResponse
        { get; set; } = null!;
}
