using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountFailedSignInConcurrencyTests
{
    [Fact]
    public async Task ConcurrentFailures_RecordOnlyOneEvent()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "failed-concurrent");

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var first = firstScope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var gate = fixture.SessionConcurrency.Arm(2);

        var firstTask = first.RecordAsync(
            user.Id, null, timeout.Token);

        var secondTask = second.RecordAsync(
            user.Id, null, timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            fixture.SessionConcurrency.Disarm();
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result => result);

        Assert.Equal(1, await fixture.Db.AccountSecurityEvents
            .CountAsync(record =>
                record.UserId == user.Id &&
                record.Type == AccountSecurityEventType.SignInFailed));
    }
}
