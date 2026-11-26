using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetAccountStateTests
{
    [Fact]
    public async Task UnchangedAccount_IsCurrent()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-state-current");

        var service = new PasswordResetAccountStateService(
            fixture.Db);

        Assert.True(await service.IsCurrentAsync(
            CreateRequest(user),
            user.SecurityStamp));
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("email")]
    [InlineData("stamp")]
    [InlineData("password-removed")]
    public async Task ChangedAccount_IsRejected(string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-state-changed");

        var request = CreateRequest(user);
        var originalStamp = user.SecurityStamp;

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var changed = await db.Users.FindAsync(user.Id);

        Assert.NotNull(changed);

        switch (scenario)
        {
            case "inactive":
                changed.IsActive = false;
                break;

            case "unconfirmed":
                changed.EmailConfirmed = false;
                break;

            case "email":
                changed.Email = $"{Guid.NewGuid():N}@example.com";
                break;

            case "stamp":
                changed.SecurityStamp = Guid.NewGuid().ToString();
                break;

            case "password-removed":
                changed.PasswordHash = null;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await db.SaveChangesAsync();

        var service = new PasswordResetAccountStateService(
            fixture.Db);

        Assert.False(await service.IsCurrentAsync(
            request,
            originalStamp));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MissingSecurityStamp_IsRejected(string? stamp)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-state-no-stamp");

        var service = new PasswordResetAccountStateService(
            fixture.Db);

        Assert.False(await service.IsCurrentAsync(
            CreateRequest(user),
            stamp));
    }
}
