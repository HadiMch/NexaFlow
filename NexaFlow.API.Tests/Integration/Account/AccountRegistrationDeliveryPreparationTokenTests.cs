using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryPreparationTokenTests
{
    [Theory]
    [InlineData("tampered")]
    [InlineData("wrong-registration")]
    [InlineData("hash-mismatch")]
    [InlineData("wrong-encryption-provider")]
    public async Task InvalidProtectedToken_IsRejected(string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedAndClaimAsync(
            (registration, delivery, token) =>
            {
                switch (reason)
                {
                    case "tampered":
                        delivery.ProtectedToken = "invalid-ciphertext";
                        break;

                    case "wrong-registration":
                        delivery.ProtectedToken =
                            test.Protector.Protect(
                                Guid.NewGuid(), token);
                        break;

                    case "hash-mismatch":
                        registration.TokenHash =
                            test.Tokens.HashToken(
                                test.Tokens.GenerateToken());
                        break;

                    case "wrong-encryption-provider":
                        var otherProtector =
                            new AccountRegistrationTokenProtector(
                                new Microsoft.AspNetCore.DataProtection
                                    .EphemeralDataProtectionProvider(),
                                test.Tokens);

                        delivery.ProtectedToken =
                            otherProtector.Protect(
                                registration.Id, token);
                        break;
                }
            });

        var prepared = await test.CreatePreparation()
            .PrepareAsync(seeded.Claim);

        Assert.Equal(
            AccountRegistrationDeliveryPreparationResult
                .InvalidProtectedToken,
            prepared.Result);

        Assert.Null(prepared.Message);
        Assert.Null(prepared.ExpiresAt);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(seeded.Delivery.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Equal(seeded.Claim.LeaseId, stored.LeaseId);
    }
}
