using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryMaintenanceRegistrationTests
{
    [Theory]
    [InlineData(typeof(AccountRegistrationDeliveryRecoveryService))]
    [InlineData(typeof(AccountRegistrationDeliveryReconciliationService))]
    public async Task MaintenanceService_IsScoped(Type serviceType)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService(serviceType);

        Assert.Same(service,
            first.ServiceProvider.GetRequiredService(serviceType));

        Assert.NotSame(service,
            second.ServiceProvider.GetRequiredService(serviceType));
    }
}
