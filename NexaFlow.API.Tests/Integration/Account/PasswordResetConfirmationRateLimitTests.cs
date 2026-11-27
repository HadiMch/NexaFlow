using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationRateLimitTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EleventhAttempt_IsRateLimited(
        bool spoofForwardedAddress)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-rate-limit");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 10; index++)
        {
            if (spoofForwardedAddress)
            {
                fixture.Client.DefaultRequestHeaders.Remove(
                    "X-Forwarded-For");

                fixture.Client.DefaultRequestHeaders.Add(
                    "X-Forwarded-For",
                    $"192.0.2.{index + 1}");
            }

            using var rejected = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                CreateDto(request.Id, "invalid-token"));

            Assert.Equal(
                HttpStatusCode.BadRequest,
                rejected.StatusCode);
        }

        using var limited = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            CreateDto(request.Id, token));

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limited.StatusCode);

        Assert.True(limited.Headers.CacheControl?.NoStore == true);

        var body = await limited.Content.ReadAsStringAsync();

        Assert.Contains("Too many requests", body);
        Assert.DoesNotContain(token, body);
        Assert.DoesNotContain(user.Email!, body);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
