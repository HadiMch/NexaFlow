using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account.EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationSuccessTests
{
    [Fact]
    public async Task ValidConfirmation_UpdatesEmailAndUsername()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-update-identity");

        var originalUserId = user.Id;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        Assert.Equal(
            EmailChangeConfirmationStatus.Success,
            result.Status);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == originalUserId);

        Assert.Equal(
            originalUserId,
            storedUser.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.UserName);

        Assert.Equal(
            verification.Request.NormalizedNewEmail,
            storedUser.NormalizedEmail);

        Assert.Equal(
            fixture.Users.NormalizeName(
                verification.Request.NewEmail),
            storedUser.NormalizedUserName);

        Assert.True(storedUser.EmailConfirmed);
    }

    [Fact]
    public async Task ValidConfirmation_ConsumesPendingRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-consume-request");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var before = DateTime.UtcNow;

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        var after = DateTime.UtcNow;

        Assert.True(result.Succeeded);

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == verification.Request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.InRange(
            stored.ConsumedAt.Value,
            before.AddTicks(-9),
            after);

        Assert.NotEqual(
            verification.Request.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ValidConfirmation_RotatesSecurityStamp()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-rotate-stamp");

        var originalSecurityStamp =
            user.SecurityStamp;

        var originalPasswordHash =
            user.PasswordHash;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == user.Id);

        Assert.False(
            string.IsNullOrWhiteSpace(
                storedUser.SecurityStamp));

        Assert.NotEqual(
            originalSecurityStamp,
            storedUser.SecurityStamp);

        Assert.Equal(
            originalPasswordHash,
            storedUser.PasswordHash);

        Assert.True(
            await fixture.Users.CheckPasswordAsync(
                storedUser,
                AuthenticationTestFixture.Password));
    }

    [Fact]
    public async Task ConsumedVerification_CannotBeReplayed()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-replay");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var confirmation = CreateConfirmation(
            verification.Request.Id,
            verification.EncodedToken);

        var firstResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.True(firstResult.Succeeded);

        var firstStoredRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        var firstStoredUser =
            await fixture.Db.Users
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == user.Id);

        var secondResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.False(secondResult.Succeeded);

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            secondResult.Status);

        var finalStoredRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        var finalStoredUser =
            await fixture.Db.Users
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == user.Id);

        Assert.Equal(
            firstStoredRequest.ConsumedAt,
            finalStoredRequest.ConsumedAt);

        Assert.Equal(
            firstStoredRequest.ConcurrencyStamp,
            finalStoredRequest.ConcurrencyStamp);

        Assert.Equal(
            firstStoredUser.SecurityStamp,
            finalStoredUser.SecurityStamp);

        Assert.Equal(
            firstStoredUser.Email,
            finalStoredUser.Email);
    }
}
