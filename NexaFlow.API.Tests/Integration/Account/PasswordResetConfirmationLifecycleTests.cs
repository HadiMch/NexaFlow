using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationLifecycleTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("invalid-expiration")]
    [InlineData("empty-id")]
    [InlineData("empty-concurrency-stamp")]
    public async Task InvalidRequestState_IsRejected(string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-lifecycle");

        var (request, token) =
            await CreateRequestAsync(fixture, user);

        switch (scenario)
        {
            case "expired":
                request.CreatedAt = DateTime.UtcNow.AddHours(-1);
                request.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
                break;

            case "future":
                request.CreatedAt = DateTime.UtcNow.AddMinutes(5);
                request.ExpiresAt = DateTime.UtcNow.AddMinutes(20);
                break;

            case "consumed":
                request.ConsumedAt = DateTime.UtcNow;
                break;

            case "cancelled":
                request.CancelledAt = DateTime.UtcNow;
                break;

            case "invalid-expiration":
                request.ExpiresAt = request.CreatedAt;
                break;

            case "empty-id":
                request.Id = Guid.Empty;
                break;

            case "empty-concurrency-stamp":
                request.ConcurrencyStamp = Guid.Empty;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));
    }
}
