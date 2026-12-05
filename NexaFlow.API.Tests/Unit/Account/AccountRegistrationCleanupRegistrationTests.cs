using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationCleanupRegistrationTests
{
    [Fact]
    public void CleanupService_IsRegisteredAsScoped()
    {
        var services = new ServiceCollection();

        services.AddAccountRegistrationModule(
            new ConfigurationBuilder().Build());

        var descriptor = Assert.Single(
            services,
            item => item.ServiceType ==
                typeof(AccountRegistrationCleanupService));

        Assert.Equal(
            ServiceLifetime.Scoped,
            descriptor.Lifetime);

        Assert.Equal(
            typeof(AccountRegistrationCleanupService),
            descriptor.ImplementationType);
    }

    [Fact]
    public void CleanupWorker_IsRegisteredIndependentlyOfDeliveryWorker()
    {
        var services = new ServiceCollection();

        services.AddAccountRegistrationModule(
            new ConfigurationBuilder().Build());

        var cleanup = Assert.Single(
            services,
            item => item.ServiceType == typeof(IHostedService) &&
                item.ImplementationType ==
                    typeof(AccountRegistrationCleanupWorker));

        var delivery = Assert.Single(
            services,
            item => item.ServiceType == typeof(IHostedService) &&
                item.ImplementationType ==
                    typeof(AccountRegistrationDeliveryWorker));

        Assert.Equal(ServiceLifetime.Singleton, cleanup.Lifetime);
        Assert.Equal(ServiceLifetime.Singleton, delivery.Lifetime);
    }
}
