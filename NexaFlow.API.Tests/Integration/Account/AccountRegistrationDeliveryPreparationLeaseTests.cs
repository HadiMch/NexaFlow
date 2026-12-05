using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryPreparationLeaseTests
{
    [Theory]
    [InlineData("wrong-delivery")]
    [InlineData("wrong-registration")]
    [InlineData("wrong-lease")]
    [InlineData("wrong-attempt")]
    [InlineData("wrong-expiration")]
    [InlineData("expired-lease")]
    [InlineData("clock-backwards")]
    public async Task InvalidClaim_CannotPrepareMessage(string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedAndClaimAsync();

        var claim = seeded.Claim;

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        switch (reason)
        {
            case "wrong-delivery":
                claim = claim with { DeliveryId = Guid.NewGuid() };
                break;

            case "wrong-registration":
                claim = claim with { RegistrationId = Guid.NewGuid() };
                break;

            case "wrong-lease":
                claim = claim with { LeaseId = Guid.NewGuid() };
                break;

            case "wrong-attempt":
                claim = claim with
                {
                    AttemptCount = claim.AttemptCount + 1
                };
                break;

            case "wrong-expiration":
                claim = claim with
                {
                    LeaseExpiresAt = claim.LeaseExpiresAt.AddSeconds(1)
                };
                break;

            case "expired-lease":
                now = claim.LeaseExpiresAt;
                break;

            case "clock-backwards":
                now = now.AddSeconds(-1);
                break;
        }

        Assert.False(await test.CreateEligibility(now)
            .IsEligibleAsync(claim));

        var prepared = await test.CreatePreparation(now)
            .PrepareAsync(claim);

        Assert.Equal(
            AccountRegistrationDeliveryPreparationResult
                .LeaseUnavailable,
            prepared.Result);

        Assert.Null(prepared.Message);
        Assert.Null(prepared.ExpiresAt);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(seeded.Delivery.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(seeded.Claim.LeaseId, stored.LeaseId);
        Assert.Equal(seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);
    }
}
