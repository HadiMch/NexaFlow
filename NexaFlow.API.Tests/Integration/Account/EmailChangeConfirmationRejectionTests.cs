using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationRejectionTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-request-id")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task InvalidRequestId_IsRejected(
        string requestId)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-invalid-request-id");

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            new ConfirmEmailChangeDto
            {
                RequestId = requestId,
                Token = "invalid-token"
            });

        Assert.False(result.Succeeded);

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingAccountId_IsRejected(
        string userId)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            userId,
            CreateConfirmation(
                Guid.NewGuid(),
                "invalid-token"));

        Assert.Equal(
            EmailChangeConfirmationStatus.InactiveAccount,
            result.Status);
    }

    [Fact]
    public async Task UnknownAccount_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            Guid.NewGuid().ToString(),
            CreateConfirmation(
                Guid.NewGuid(),
                "invalid-token"));

        Assert.Equal(
            EmailChangeConfirmationStatus.InactiveAccount,
            result.Status);
    }

    [Fact]
    public async Task UnknownRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-unknown-request");

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                Guid.NewGuid(),
                "invalid-token"));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);
    }

    [Fact]
    public async Task InactiveAccount_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-inactive-account");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        user.IsActive = false;

        Assert.True(
            (await fixture.Users.UpdateAsync(user))
                .Succeeded);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.InactiveAccount,
            result.Status);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.Null(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);
    }

    [Fact]
    public async Task AnotherAccountsRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "confirm-request-owner");

        var otherUser = await fixture.CreateUserAsync(
            "confirm-request-other");

        var ownerEmail = owner.Email;
        var otherEmail = otherUser.Email;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, owner);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            otherUser.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);

        var storedOwner = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == owner.Id);

        var storedOther = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == otherUser.Id);

        Assert.Equal(ownerEmail, storedOwner.Email);
        Assert.Equal(otherEmail, storedOther.Email);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.Null(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);

        Assert.Equal(
            verification.Request.ConcurrencyStamp,
            storedRequest.ConcurrencyStamp);

        // The legitimate owner can still confirm.
        var ownerResult = await service.ConfirmAsync(
            owner.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(ownerResult.Succeeded);
    }

    [Fact]
    public async Task InvalidToken_PreservesAccountAndRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-invalid-token");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalSecurityStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                "invalid-token"));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            originalEmail,
            storedUser.Email);

        Assert.Equal(
            originalUsername,
            storedUser.UserName);

        Assert.Equal(
            originalSecurityStamp,
            storedUser.SecurityStamp);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.Null(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);

        Assert.Equal(
            verification.Request.ConcurrencyStamp,
            storedRequest.ConcurrencyStamp);

        var validResult = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(validResult.Succeeded);
    }

    [Fact]
    public async Task CancelledRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-cancelled-request");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var store = new PendingEmailChangeStore(
            fixture.Db,
            TimeProvider.System);

        Assert.True(
            await store.CancelAsync(
                verification.Request.Id,
                user.Id));

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.NotNull(storedRequest.CancelledAt);
        Assert.Null(storedRequest.ConsumedAt);
    }
}