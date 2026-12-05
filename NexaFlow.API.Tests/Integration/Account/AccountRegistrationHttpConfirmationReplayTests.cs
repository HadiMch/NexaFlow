using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpConfirmationReplayTests
{
    [Fact]
    public async Task ConsumedVerification_CannotBeReplayed()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var first = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ConfirmEndpoint,
            csrf,
            confirmation);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var original = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var membership =
            await fixture.Db.WorkspaceMemberships
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == original.Id);

        using var replay = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ConfirmEndpoint,
            csrf,
            confirmation);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            replay.StatusCode);

        var stored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.True(stored.EmailConfirmed);

        Assert.Equal(
            original.SecurityStamp,
            stored.SecurityStamp);

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(item => item.UserId == stored.Id)
            .ToListAsync();

        Assert.Equal(
            membership.WorkspaceId,
            Assert.Single(memberships).WorkspaceId);

        Assert.False(replay.Headers.Contains("Set-Cookie"));
    }
}
