using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeIssuanceSecurityTests
{
    [Fact]
    public async Task CurrentAccountState_AllowsPersistence()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-issuance-current");

        var request = CreateRequest(user);

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        Assert.True(await store.ReplaceForAccountAsync(
            request, user.SecurityStamp!));

        Assert.True(await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .AnyAsync(item => item.Id == request.Id));
    }

    [Theory]
    [InlineData("security-stamp")]
    [InlineData("email")]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    public async Task ObsoleteAccountState_RejectsPersistence(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-issuance-obsolete");

        var request = CreateRequest(user);
        var stamp = user.SecurityStamp!;

        switch (scenario)
        {
            case "security-stamp":
                user.SecurityStamp = Guid.NewGuid().ToString();
                break;

            case "email":
                user.Email =
                    $"changed-{Guid.NewGuid():N}@example.com";
                break;

            case "inactive":
                user.IsActive = false;
                break;

            case "unconfirmed":
                user.EmailConfirmed = false;
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(scenario));
        }

        await fixture.Db.SaveChangesAsync();

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        Assert.False(await store.ReplaceForAccountAsync(
            request, stamp));

        Assert.False(await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(fixture.Db.Database.CurrentTransaction);
        Assert.Empty(fixture.Db.ChangeTracker.Entries());
        Assert.Empty(fixture.EmailSender.Messages);
    }
}
