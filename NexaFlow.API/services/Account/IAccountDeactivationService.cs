using Fido2NetLib;

namespace NexaFlow.API.Services.Account;

public interface IAccountDeactivationService
{
    Task<AccountDeactivationStatus> DeactivateAsync(
        string userId,
        Guid sessionId,
        string expectedSecurityStamp,
        string? password,
        string? code,
        bool useRecoveryCode,
        CancellationToken ct,
        Guid? passkeyCeremonyId = null,
        AuthenticatorAssertionRawResponse? passkeyAssertion = null);
}
