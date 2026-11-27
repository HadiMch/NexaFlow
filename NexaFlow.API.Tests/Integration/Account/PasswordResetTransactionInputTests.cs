using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionInputTests
{
    [Theory]
    [InlineData("empty")]
    [InlineData("whitespace")]
    [InlineData("too-short")]
    [InlineData("too-long")]
    [InlineData("mismatch")]
    public async Task InvalidPasswordInput_PreservesRequest(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-input-boundary");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var password = scenario switch
        {
            "empty" => "",
            "whitespace" => new string(' ', 14),
            "too-short" => new string('a', 13),
            "too-long" => new string('a', 257),
            "mismatch" => NewPassword,
            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario))
        };

        var result = await ConfirmAsync(
            fixture,
            new ConfirmPasswordResetDto
            {
                RequestId = request.Id.ToString("D"),
                Token = token,
                NewPassword = password,
                ConfirmNewPassword = scenario == "mismatch"
                    ? "DifferentPassword!2026"
                    : password
            });

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidPassword,
            result.Status);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);
    }

    [Theory]
    [InlineData(14)]
    [InlineData(256)]
    public async Task ValidPasswordLength_IsAccepted(int length)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-valid-boundary");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var password = "Ab1!" +
            new string('x', length - 4);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token, password));

        Assert.True(result.Succeeded);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, password));
    }
}
