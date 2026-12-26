using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationPersistentKeyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PersistentKeys_RequireMatchingApplicationIdentity(
        bool sameApplication)
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(
                Path.GetTempPath(),
                $"nexaflow-key-test-{Guid.NewGuid():N}"));

        try
        {
            var tokens = new WorkspaceInvitationTokenService(
                new AccountVerificationTokenService());

            var invitationId = Guid.NewGuid();
            var token = tokens.GenerateToken();

            var firstProvider = DataProtectionProvider.Create(
                directory,
                builder => builder.SetApplicationName(
                    "NexaFlow.Test"));

            var firstProtector =
                new WorkspaceInvitationTokenProtector(
                    firstProvider, tokens);

            var encrypted = firstProtector.Protect(
                invitationId, token);

            Assert.NotEqual(token, encrypted);

            Assert.NotEmpty(
                directory.GetFiles("key-*.xml"));

            var secondProvider = DataProtectionProvider.Create(
                directory,
                builder => builder.SetApplicationName(
                    sameApplication
                        ? "NexaFlow.Test"
                        : "NexaFlow.OtherApplication"));

            var secondProtector =
                new WorkspaceInvitationTokenProtector(
                    secondProvider, tokens);

            Assert.Equal(
                sameApplication,
                secondProtector.TryUnprotect(
                    invitationId,
                    encrypted,
                    out var recovered));

            Assert.Equal(
                sameApplication ? token : string.Empty,
                recovered);

            Assert.False(secondProtector.TryUnprotect(
                Guid.NewGuid(),
                encrypted,
                out _));
        }
        finally
        {
            Directory.Delete(
                directory.FullName,
                recursive: true);
        }
    }
}
