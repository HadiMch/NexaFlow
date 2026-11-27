using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetCrossWorkflowTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PasswordReset_InvalidatesEmailChangeOnlyOnSuccess(
        bool successful)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-cross-workflow");

        var (email, syntheticReset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Remove(syntheticReset);
        await fixture.Db.SaveChangesAsync();

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(
                request.Id,
                token,
                successful
                    ? NewPassword
                    : AuthenticationTestFixture.Password));

        Assert.Equal(successful, result.Succeeded);

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(storedEmail.ConsumedAt);
        Assert.Null(storedReset.CancelledAt);

        if (successful)
        {
            Assert.NotNull(storedEmail.CancelledAt);
            Assert.NotNull(storedReset.ConsumedAt);

            Assert.NotEqual(
                email.ConcurrencyStamp,
                storedEmail.ConcurrencyStamp);
        }
        else
        {
            Assert.Null(storedEmail.CancelledAt);
            Assert.Null(storedReset.ConsumedAt);

            Assert.Equal(
                email.ConcurrencyStamp,
                storedEmail.ConcurrencyStamp);
        }
    }
}
