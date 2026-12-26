using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpConfirmationTests
{
    [Fact]
    public async Task ValidConfirmation_ActivatesAccountAndCreatesWorkspace()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var original = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ConfirmEndpoint,
            csrf,
            confirmation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("requiresSignIn", body);
        Assert.DoesNotContain(confirmation.Token, body);
        Assert.DoesNotContain(confirmation.Password, body);

        Assert.False(response.Headers.Contains("Set-Cookie"));

        var user = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.True(user.EmailConfirmed);
        Assert.True(user.IsActive);

        Assert.NotEqual(
            original.SecurityStamp,
            user.SecurityStamp);

        Assert.Equal(
            original.PasswordHash,
            user.PasswordHash);

        var registration =
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == confirmation.RequestId);

        Assert.NotNull(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        var membership =
            await fixture.Db.WorkspaceMemberships
                .AsNoTracking()
                .Include(item => item.Workspace)
                .SingleAsync(item =>
                    item.UserId == user.Id);

        Assert.Equal(
            WorkspaceRole.Owner,
            membership.Role);

        Assert.Equal(
            "HTTP registration workspace",
            membership.Workspace.Name);

        var delivery =
            await fixture.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == registration.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Cancelled,
            delivery.Status);

        Assert.Null(delivery.ProtectedToken);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(item => item.UserId == user.Id));
    }
}
