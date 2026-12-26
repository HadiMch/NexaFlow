using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationStartupTests
{
    [Fact]
    public async Task DisabledRegistration_DoesNotRequireEncryptionProvider()
    {
        using var provider = new ServiceCollection()
            .BuildServiceProvider();

        var validator = CreateValidator(provider, false, false);

        await validator.StartingAsync(CancellationToken.None);
        await validator.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task EnabledRegistrationWithoutDelivery_IsRejected()
    {
        using var provider = new ServiceCollection()
            .BuildServiceProvider();

        var validator = CreateValidator(provider, true, false);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => validator.StartingAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EnabledDeliveryWithoutProvider_IsRejected(
        bool registrationEnabled)
    {
        using var provider = new ServiceCollection()
            .BuildServiceProvider();

        var validator = CreateValidator(
            provider, registrationEnabled, true);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => validator.StartingAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EnabledDelivery_ResolvesProvider(
        bool registrationEnabled)
    {
        var resolutions = 0;

        var services = new ServiceCollection();

        services.AddSingleton<AccountRegistrationKeyProvider>(_ =>
        {
            resolutions++;

            return new AccountRegistrationKeyProvider(
                new EphemeralDataProtectionProvider());
        });

        using var provider = services.BuildServiceProvider();

        var validator = CreateValidator(
            provider, registrationEnabled, true);

        await validator.StartingAsync(CancellationToken.None);
        await validator.StartAsync(CancellationToken.None);

        Assert.Equal(1, resolutions);
    }

    [Fact]
    public async Task CancelledStartup_IsRejected()
    {
        using var provider = new ServiceCollection()
            .BuildServiceProvider();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var validator = CreateValidator(provider, false, false);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => validator.StartingAsync(cancellation.Token));
    }

    private static AccountRegistrationKeyStartupValidator
        CreateValidator(
            IServiceProvider provider,
            bool registrationEnabled,
            bool deliveryEnabled)
    {
        return new AccountRegistrationKeyStartupValidator(
            provider,
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = deliveryEnabled
                }),
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = registrationEnabled
                }));
    }
}
