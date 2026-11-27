using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestReplacementRaceTests
{
    [Fact]
    public async Task ReplacedRequest_IsNotDeliveredOrAllowedToCancelReplacement()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-delivery-replacement-race");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<EmailChangeRequestService>();

        var account = await db.Users.SingleAsync(
            item => item.Id == user.Id);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = fixture.VerificationDeliveryConcurrency;
        var gate = interceptor.Arm();

        var issuance = service.RequestAsync(
            account,
            new RequestEmailChangeDto
            {
                NewEmail = $"{Guid.NewGuid():N}@example.com",
                CurrentPassword = AuthenticationTestFixture.Password
            },
            timeout.Token);

        PendingEmailChange? replacement = null;

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(issuance.IsCompleted);

            replacement =
                EmailChangeIssuanceTestHelper.CreateRequest(user);

            var store = new PendingEmailChangeStore(
                fixture.Db, TimeProvider.System);

            Assert.True(await store.ReplaceForAccountAsync(
                replacement,
                user.SecurityStamp!,
                timeout.Token));
        }
        finally
        {
            interceptor.Disarm();
            await issuance;
        }

        Assert.Equal(
            EmailChangeRequestStatus.ConcurrentModification,
            (await issuance).Status);

        Assert.NotNull(replacement);

        var requests = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        var previous = Assert.Single(
            requests, item => item.Id != replacement.Id);

        Assert.NotNull(previous.CancelledAt);
        Assert.Null(previous.ConsumedAt);

        var current = Assert.Single(
            requests, item => item.Id == replacement.Id);

        Assert.Null(current.CancelledAt);
        Assert.Null(current.ConsumedAt);

        Assert.Equal(replacement.ConcurrencyStamp,
            current.ConcurrencyStamp);

        Assert.Equal(replacement.TokenHash, current.TokenHash);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
