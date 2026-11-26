using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorExpirationTests
{
    [Theory]
    [InlineData(-120)]
    [InlineData(-121)]
    [InlineData(-3600)]
    [InlineData(3600)]
    public async Task InvalidSubmissionAge_IsRejected(
        int offsetSeconds)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-expiration");

        var submittedAt = DateTimeOffset.UtcNow
            .AddSeconds(offsetSeconds);

        Assert.Equal(
            PasswordResetProcessingResult.ExpiredSubmission,
            await ProcessAsync(
                fixture,
                user.Email!,
                submittedAt));

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task RecentSubmission_CanBeProcessed()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-recent");

        Assert.Equal(
            PasswordResetProcessingResult.EmailSent,
            await ProcessAsync(
                fixture,
                user.Email!,
                DateTimeOffset.UtcNow.AddSeconds(-30)));

        Assert.Single(fixture.EmailSender.Messages);
    }
}
