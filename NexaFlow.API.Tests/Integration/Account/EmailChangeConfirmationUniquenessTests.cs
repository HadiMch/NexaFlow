using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationUniquenessTests
{
    [Fact]
    public async Task EmailBecomesUnavailable_ConfirmationIsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-email-conflict");

        var otherUser = await fixture.CreateUserAsync(
            "confirm-email-conflict-other");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalSecurityStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var update = await fixture.Users.SetEmailAsync(
            otherUser,
            verification.Request.NewEmail);

        Assert.True(update.Succeeded);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.EmailUnavailable,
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

        var storedOther = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == otherUser.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedOther.Email);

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
    }

    [Fact]
    public async Task UsernameBecomesUnavailable_ConfirmationIsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-username-conflict");

        var otherUser = await fixture.CreateUserAsync(
            "confirm-username-conflict-other");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalSecurityStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var update =
            await fixture.Users.SetUserNameAsync(
                otherUser,
                verification.Request.NewEmail);

        Assert.True(update.Succeeded);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.EmailUnavailable,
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

        var storedOther = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == otherUser.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedOther.UserName);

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
    }

    [Fact]
    public async Task ResolvedEmailConflict_AllowsValidConfirmation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-resolved-conflict");

        var otherUser = await fixture.CreateUserAsync(
            "confirm-resolved-conflict-other");

        var otherOriginalEmail = otherUser.Email!;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        Assert.True(
            (await fixture.Users.SetEmailAsync(
                otherUser,
                verification.Request.NewEmail))
                .Succeeded);

        var service = CreateService(fixture);

        var confirmation = CreateConfirmation(
            verification.Request.Id,
            verification.EncodedToken);

        var firstResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.Equal(
            EmailChangeConfirmationStatus.EmailUnavailable,
            firstResult.Status);

        var reloadedOther =
            await fixture.ReloadUserAsync(otherUser.Id);

        Assert.True(
            (await fixture.Users.SetEmailAsync(
                reloadedOther,
                otherOriginalEmail))
                .Succeeded);

        var secondResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.True(secondResult.Succeeded);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.UserName);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.NotNull(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);
    }
}