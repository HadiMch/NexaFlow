using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyEnrollmentConcurrencyTests
{
    private const string ValidOptions =
        """{"challenge":"AQID"}""";

    [Fact]
    public async Task ConcurrentCompletion_AtMaximumLimit_DoesNotExceedLimit()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-enrollment-concurrent-limit");

        var maximum = 10;

        fixture.Db.Set<AccountPasskey>().AddRange(
            Enumerable.Range(1, maximum).Select(index =>
                new AccountPasskey
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    CredentialId = Guid.NewGuid().ToByteArray(),
                    PublicKey = [1, 2, 3],
                    SignatureCounter = 0,
                    AaGuid = Guid.Empty,
                    Name = $"Existing passkey {index}",
                    Transports = "[]",
                    BackupEligible = false,
                    BackupState = false,
                    CreatedAt = DateTimeOffset.UtcNow
                }));

        var firstSession = Guid.NewGuid();
        var secondSession = Guid.NewGuid();

        AccountPasskeyCeremony CreateCeremony(Guid sessionId) =>
            new()
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                SessionId = sessionId,
                Purpose = AccountPasskeyCeremonyPurpose.Enrollment,
                OptionsJson = ValidOptions,
                ChallengeHash =
                    AccountPasskeyChallenge.HashFromOptions(ValidOptions),
                SecurityStamp = user.SecurityStamp,
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
            };

        var firstCeremony = CreateCeremony(firstSession);
        var secondCeremony = CreateCeremony(secondSession);

        fixture.Db.Set<AccountPasskeyCeremony>().AddRange(
            firstCeremony,
            secondCeremony);

        await fixture.Db.SaveChangesAsync();

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<AccountPasskeyEnrollmentCompletionService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<AccountPasskeyEnrollmentCompletionService>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        fixture.PasskeyEnrollmentConcurrency.Arm();

        var firstTask = firstService.CompleteAsync(
            user.Id,
            firstSession,
            user.SecurityStamp!,
            firstCeremony.Id,
            "First concurrent passkey",
            null!,
            timeout.Token);

        var secondTask = secondService.CompleteAsync(
            user.Id,
            secondSession,
            user.SecurityStamp!,
            secondCeremony.Id,
            "Second concurrent passkey",
            null!,
            timeout.Token);

        try
        {
            await fixture.PasskeyEnrollmentConcurrency
                .WaitForFirstLockAsync(timeout.Token);

            await fixture.PasskeyEnrollmentConcurrency
                .WaitForSecondAttemptAsync(timeout.Token);

            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
            Assert.Equal(
                2,
                fixture.PasskeyEnrollmentConcurrency.LockAttempts);
        }
        finally
        {
            fixture.PasskeyEnrollmentConcurrency.Disarm();
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.All(results, result => Assert.Null(result));

        Assert.Equal(
            maximum,
            await fixture.Db.Set<AccountPasskey>()
                .CountAsync(x =>
                    x.UserId == user.Id &&
                    x.RevokedAt == null));

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
    }
}