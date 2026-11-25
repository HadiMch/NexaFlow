using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationRollbackTests
{
    [Fact]
    public async Task UsernameUpdateFailure_RollsBackEntireConfirmation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-partial-rollback");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalNormalizedEmail = user.NormalizedEmail;
        var originalNormalizedUsername = user.NormalizedUserName;
        var originalSecurityStamp = user.SecurityStamp;
        var originalConcurrencyStamp = user.ConcurrencyStamp;
        var originalPasswordHash = user.PasswordHash;
        var originalEmailConfirmed = user.EmailConfirmed;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var failingValidator =
            new RejectTargetUsernameValidator(
                fixture.Db,
                verification.Request.NewEmail,
                originalUsername!);

        fixture.Users.UserValidators.Add(
            failingValidator);

        var service = CreateService(fixture);

        var confirmation = CreateConfirmation(
            verification.Request.Id,
            verification.EncodedToken);

        try
        {
            var result = await service.ConfirmAsync(
                user.Id,
                confirmation);

            Assert.Equal(
                EmailChangeConfirmationStatus.UpdateFailed,
                result.Status);

            Assert.True(
                failingValidator.PartialUpdateObserved);

            Assert.Null(
                fixture.Db.Database.CurrentTransaction);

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
                originalNormalizedEmail,
                storedUser.NormalizedEmail);

            Assert.Equal(
                originalNormalizedUsername,
                storedUser.NormalizedUserName);

            Assert.Equal(
                originalSecurityStamp,
                storedUser.SecurityStamp);

            Assert.Equal(
                originalConcurrencyStamp,
                storedUser.ConcurrencyStamp);

            Assert.Equal(
                originalPasswordHash,
                storedUser.PasswordHash);

            Assert.Equal(
                originalEmailConfirmed,
                storedUser.EmailConfirmed);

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

            Assert.Equal(
                verification.Request.TokenHash,
                storedRequest.TokenHash);

            Assert.Empty(
                fixture.Db.ChangeTracker.Entries());

            // Ensure no rolled-back modifications remain
            // capable of being persisted accidentally.
            Assert.Equal(
                0,
                await fixture.Db.SaveChangesAsync());
        }
        finally
        {
            fixture.Users.UserValidators.Remove(
                failingValidator);
        }

        // A failed transaction must not permanently
        // invalidate an otherwise valid request.
        var retryResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.True(retryResult.Succeeded);

        var finalUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            finalUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            finalUser.UserName);

        var finalRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.NotNull(finalRequest.ConsumedAt);
        Assert.Null(finalRequest.CancelledAt);
    }

    private sealed class RejectTargetUsernameValidator(
        AppDbContext db,
        string targetEmail,
        string originalUsername)
        : IUserValidator<ApplicationUser>
    {
        public bool PartialUpdateObserved
        {
            get;
            private set;
        }

        public async Task<IdentityResult> ValidateAsync(
            UserManager<ApplicationUser> manager,
            ApplicationUser user)
        {
            if (!string.Equals(
                    user.UserName,
                    targetEmail,
                    StringComparison.Ordinal))
            {
                return IdentityResult.Success;
            }

            Assert.NotNull(
                db.Database.CurrentTransaction);

            var persistedUser = await db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Id == user.Id);

            PartialUpdateObserved =
                string.Equals(
                    persistedUser.Email,
                    targetEmail,
                    StringComparison.Ordinal) &&
                string.Equals(
                    persistedUser.UserName,
                    originalUsername,
                    StringComparison.Ordinal);

            return IdentityResult.Failed(
                new IdentityError
                {
                    Code = "ForcedUsernameUpdateFailure",
                    Description =
                        "Simulated username validation failure."
                });
        }
    }
}