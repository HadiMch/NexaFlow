using Fido2NetLib;
using Fido2NetLib.Objects;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Passkeys;

public sealed class Fido2AccountPasskeyAssertionVerifier(
    IFido2 fido2) : IAccountPasskeyAssertionVerifier
{
    public async Task<uint> VerifyAsync(
        AuthenticatorAssertionRawResponse response,
        AssertionOptions options,
        AccountPasskey passkey,
        byte[] expectedUserHandle,
        CancellationToken ct)
    {
        var result = await fido2.MakeAssertionAsync(
            new MakeAssertionParams
            {
                AssertionResponse = response,
                OriginalOptions = options,
                StoredPublicKey = passkey.PublicKey,
                StoredSignatureCounter = passkey.SignatureCounter,
                IsUserHandleOwnerOfCredentialIdCallback =
                    (args, _) => Task.FromResult(
                        args.UserHandle.SequenceEqual(expectedUserHandle) &&
                        args.CredentialId.SequenceEqual(passkey.CredentialId))
            },
            ct);

        return result.SignCount;
    }
}