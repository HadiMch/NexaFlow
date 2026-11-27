using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .VerificationDeliveryRaceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestDeliveryRaceTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("stamp")]
    public async Task AccountChangedBeforeValidation_SuppressesEmail(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-delivery-account-race");

        var originalEmail = user.Email;
        var userId = user.Id;

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<EmailChangeRequestService>();

        var account = await db.Users.SingleAsync(
            item => item.Id == userId);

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

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(issuance.IsCompleted);

            Assert.True(await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .AnyAsync(item => item.UserId == userId));

            await MutateAccountAsync(
                fixture,
                userId,
                scenario,
                timeout.Token);
        }
        finally
        {
            interceptor.Disarm();
            await issuance;
        }

        var result = await issuance;

        Assert.Equal(
            EmailChangeRequestStatus.ConcurrentModification,
            result.Status);

        Assert.False(result.Succeeded);
        Assert.Null(result.ExpiresAt);

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == userId);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        var current = await fixture.ReloadUserAsync(userId);

        Assert.Equal(originalEmail, current.Email);

        Assert.Empty(fixture.EmailSender.Messages);
        Assert.Null(db.Database.CurrentTransaction);
    }
}
