using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.Account;


namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationPersistentKeyTests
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
                $"nexaflow-registration-key-test-{Guid.NewGuid():N}"));

        try
        {
            var tokens = new AccountRegistrationTokenService(
                new AccountVerificationTokenService());

            var registrationId = Guid.NewGuid();
            var token = tokens.GenerateToken();

            var firstProvider = DataProtectionProvider.Create(
                directory,
                builder => builder.SetApplicationName(
                    "NexaFlow.Test"));

            var firstProtector =
                new AccountRegistrationTokenProtector(
                    firstProvider, tokens);

            var encrypted = firstProtector.Protect(
                registrationId, token);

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
                new AccountRegistrationTokenProtector(
                    secondProvider, tokens);

            Assert.Equal(
                sameApplication,
                secondProtector.TryUnprotect(
                    registrationId,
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
