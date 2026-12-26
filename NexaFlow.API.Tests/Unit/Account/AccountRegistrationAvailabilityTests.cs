using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationAvailabilityTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void Availability_RequiresBothModulesEnabled(
        bool registrationEnabled,
        bool deliveryEnabled,
        bool expected)
    {
        var registration =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = registrationEnabled
                });

        var delivery =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = deliveryEnabled
                });

        var availability = new AccountRegistrationAvailability(
            registration, delivery);

        Assert.Equal(expected, availability.IsAvailable);
    }

    [Fact]
    public void CleanupConfiguration_DoesNotControlRegistration()
    {
        var registration =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = true,
                    CleanupEnabled = false
                });

        var delivery =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = true
                });

        var availability = new AccountRegistrationAvailability(
            registration, delivery);

        Assert.True(availability.IsAvailable);
    }
}
