using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorEligibilityTests
{
    [Fact]
    public async Task UnknownAccount_DoesNotReceiveEmail()
    {
        await using var fixture = new AuthenticationTestFixture();

        var email = $"{Guid.NewGuid():N}@example.com";

        Assert.Equal(
            PasswordResetProcessingResult.IneligibleAccount,
            await ProcessAsync(fixture, email));

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.OriginalEmail == email));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task IneligibleAccount_DoesNotCreateRequest(
        bool active,
        bool confirmed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-ineligible",
            emailConfirmed: confirmed,
            isActive: active);

        Assert.Equal(
            PasswordResetProcessingResult.IneligibleAccount,
            await ProcessAsync(fixture, user.Email!));

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task RepeatedSubmission_PreservesOriginalLink()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-repeat");

        Assert.Equal(
            PasswordResetProcessingResult.EmailSent,
            await ProcessAsync(fixture, user.Email!));

        var original = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(
            PasswordResetProcessingResult.Throttled,
            await ProcessAsync(fixture, user.Email!));

        Assert.Single(fixture.EmailSender.Messages);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(original.Id, stored.Id);
        Assert.Equal(original.TokenHash, stored.TokenHash);
        Assert.Equal(original.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
    }

    [Fact]
    public async Task NormalizedEmail_UsesStoredRecipient()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-normalized");

        Assert.Equal(
            PasswordResetProcessingResult.EmailSent,
            await ProcessAsync(
                fixture,
                $"  {user.Email!.ToUpperInvariant()}  "));

        var message = Assert.Single(fixture.EmailSender.Messages);

        Assert.Equal(user.Email, message.ToAddress);
    }
}
