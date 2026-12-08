using Fido2NetLib;
using Fido2NetLib.Objects;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Passkeys;

public interface IAccountPasskeyAssertionVerifier
{
    Task<uint> VerifyAsync(
        AuthenticatorAssertionRawResponse response,
        AssertionOptions options,
        AccountPasskey passkey,
        byte[] expectedUserHandle,
        CancellationToken ct);
}