using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestReplacementTests
{
    [Fact]
    public async Task NewRequest_CancelsPreviousPendingRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-replace");

        var firstEmail = CreateEmail();
        var secondEmail = CreateEmail();

        var firstResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(firstEmail));

        Assert.True(firstResult.Succeeded);

        var firstRequest = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        var secondResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(secondEmail));

        Assert.True(secondResult.Succeeded);

        var requests = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        var previous = requests.Single(
            item => item.Id == firstRequest.Id);

        var current = requests.Single(
            item => item.Id != firstRequest.Id);

        Assert.NotNull(previous.CancelledAt);
        Assert.Null(previous.ConsumedAt);

        Assert.NotEqual(
            firstRequest.ConcurrencyStamp,
            previous.ConcurrencyStamp);

        Assert.Null(current.CancelledAt);
        Assert.Null(current.ConsumedAt);

        Assert.Equal(secondEmail, current.NewEmail);

        Assert.Equal(2, fixture.EmailSender.Messages.Count);
    }

    [Fact]
    public async Task ExpiredRequest_IsCancelledAndReplaced()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-replace-expired");

        var firstResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(CreateEmail()));

        Assert.True(firstResult.Succeeded);

        var previous = await fixture.Db.PendingEmailChanges
            .SingleAsync(item => item.UserId == user.Id);

        previous.CreatedAt = DateTime.UtcNow.AddHours(-2);
        previous.ExpiresAt = DateTime.UtcNow.AddHours(-1);
        previous.ConcurrencyStamp = Guid.NewGuid();

        await fixture.Db.SaveChangesAsync();

        var previousId = previous.Id;

        var secondResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(CreateEmail()));

        Assert.True(secondResult.Succeeded);

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == previousId);

        Assert.NotNull(stored.CancelledAt);

        var activeRequests = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.CancelledAt == null &&
                item.ConsumedAt == null)
            .ToListAsync();

        var active = Assert.Single(activeRequests);

        Assert.NotEqual(previousId, active.Id);

        Assert.True(active.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task InvalidReplacement_PreservesExistingRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-replace-invalid");

        var firstResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(CreateEmail()));

        Assert.True(firstResult.Succeeded);

        var previous = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        var replacement = CreateRequest(CreateEmail());

        replacement.CurrentPassword = "incorrect-password";

        var secondResult = await fixture.EmailChangeRequests
            .RequestAsync(user, replacement);

        Assert.False(secondResult.Succeeded);

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(previous.Id, stored.Id);
        Assert.Equal(previous.TokenHash, stored.TokenHash);

        Assert.Equal(
            previous.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.Single(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task Replacement_DoesNotAffectAnotherAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var firstUser =
            await fixture.CreateUserAsync("email-isolation-first");

        var secondUser =
            await fixture.CreateUserAsync("email-isolation-second");

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                firstUser,
                CreateRequest(CreateEmail()))).Succeeded);

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                secondUser,
                CreateRequest(CreateEmail()))).Succeeded);

        var secondUserRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == secondUser.Id);

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                firstUser,
                CreateRequest(CreateEmail()))).Succeeded);

        var unchanged = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == secondUserRequest.Id);

        Assert.Null(unchanged.CancelledAt);
        Assert.Null(unchanged.ConsumedAt);

        Assert.Equal(
            secondUserRequest.TokenHash,
            unchanged.TokenHash);

        Assert.Equal(
            secondUserRequest.ConcurrencyStamp,
            unchanged.ConcurrencyStamp);

        Assert.Equal(3, fixture.EmailSender.Messages.Count);
    }

    private static string CreateEmail()
    {
        return $"replacement-{Guid.NewGuid():N}@example.com";
    }

    private static RequestEmailChangeDto CreateRequest(
        string email)
    {
        return new RequestEmailChangeDto
        {
            NewEmail = email,
            CurrentPassword =
                AuthenticationTestFixture.Password
        };
    }
}