using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationEncryptionIsolationTests
{
    [Fact]
    public void RegistrationAndInvitation_UseDifferentApplicationNames()
    {
        Assert.NotEqual(
            AccountRegistrationKeyProviderFactory.ApplicationName,
            WorkspaceInvitationKeyProviderFactory.ApplicationName);
    }

    [Fact]
    public void RegistrationAndInvitation_CannotDecryptEachOthersTokens()
    {
        var provider = new EphemeralDataProtectionProvider();
        var verification = new AccountVerificationTokenService();

        var registrationTokens =
            new AccountRegistrationTokenService(verification);

        var invitationTokens =
            new WorkspaceInvitationTokenService(verification);

        var registration = new AccountRegistrationTokenProtector(
            provider, registrationTokens);

        var invitation = new WorkspaceInvitationTokenProtector(
            provider, invitationTokens);

        var id = Guid.NewGuid();

        var registrationToken = registrationTokens.GenerateToken();
        var invitationToken = invitationTokens.GenerateToken();

        var registrationPayload =
            registration.Protect(id, registrationToken);

        var invitationPayload =
            invitation.Protect(id, invitationToken);

        Assert.True(registration.TryUnprotect(
            id, registrationPayload, out var recoveredRegistration));

        Assert.True(invitation.TryUnprotect(
            id, invitationPayload, out var recoveredInvitation));

        Assert.Equal(registrationToken, recoveredRegistration);
        Assert.Equal(invitationToken, recoveredInvitation);

        Assert.False(registration.TryUnprotect(
            id, invitationPayload, out _));

        Assert.False(invitation.TryUnprotect(
            id, registrationPayload, out _));
    }
}
