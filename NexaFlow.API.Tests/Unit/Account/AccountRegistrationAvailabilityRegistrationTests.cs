using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationAvailabilityRegistrationTests
{
    [Fact]
    public void AvailabilityGuard_IsRegisteredAsScoped()
    {
        var services = new ServiceCollection();

        services.AddAccountRegistrationModule(
            new ConfigurationBuilder().Build());

        var descriptor = Assert.Single(
            services,
            item => item.ServiceType ==
                typeof(AccountRegistrationAvailability));

        Assert.Equal(
            ServiceLifetime.Scoped,
            descriptor.Lifetime);

        Assert.Equal(
            typeof(AccountRegistrationAvailability),
            descriptor.ImplementationType);
    }

    [Fact]
    public void DisabledAvailabilityGuard_DoesNotRequireEncryption()
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddAccountRegistrationModule(
            new ConfigurationBuilder().Build());

        using var provider =
            services.BuildServiceProvider();

        using var scope = provider.CreateScope();

        var availability = scope.ServiceProvider
            .GetRequiredService<AccountRegistrationAvailability>();

        Assert.False(availability.IsAvailable);
    }
}
