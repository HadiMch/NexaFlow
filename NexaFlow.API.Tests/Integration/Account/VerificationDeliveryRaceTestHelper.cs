using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class VerificationDeliveryRaceTestHelper
{
    internal static async Task MutateAccountAsync(
        AuthenticationTestFixture fixture,
        string userId,
        string scenario,
        CancellationToken cancellationToken)
    {
        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var user = await db.Users.SingleAsync(
            item => item.Id == userId,
            cancellationToken);

        switch (scenario)
        {
            case "password":
                var service = scope.ServiceProvider
                    .GetRequiredService<AccountPasswordService>();

                var result = await service.ChangePasswordAsync(
                    user,
                    AccountPasswordTransactionTestHelper.CreateRequest(),
                    cancellationToken);

                Assert.True(result.Succeeded);
                return;

            case "inactive":
                user.IsActive = false;
                break;

            case "unconfirmed":
                user.EmailConfirmed = false;
                break;

            case "stamp":
                user.SecurityStamp = Guid.NewGuid().ToString();
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
