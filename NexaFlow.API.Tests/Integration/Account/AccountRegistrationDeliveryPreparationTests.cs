using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryPreparationTests
{
    [Fact]
    public async Task ValidOwnedLease_PreparesVerificationMessage()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedAndClaimAsync();

        var registration = await test.Queue.Fixture.Db
            .PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == seeded.Delivery.RegistrationId);

        var prepared = await test.CreatePreparation()
            .PrepareAsync(seeded.Claim);

        Assert.Equal(
            AccountRegistrationDeliveryPreparationResult.Ready,
            prepared.Result);

        Assert.NotNull(prepared.Message);

        Assert.Equal(
            registration.Email,
            prepared.Message.ToAddress);

        Assert.Equal(
            registration.ExpiresAt,
            prepared.ExpiresAt);

        var link = prepared.Message.TextBody.Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://", StringComparison.Ordinal));

        var uri = new Uri(link);

        Assert.Empty(uri.Query);
        Assert.Equal(
            "/account/verify-registration",
            uri.AbsolutePath);

        var parameters = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        Assert.Equal(
            registration.Id.ToString("D"),
            parameters["requestId"].ToString());

        var decoded = Encoding.UTF8.GetString(
            WebEncoders.Base64UrlDecode(
                parameters["token"].ToString()));

        Assert.Equal(seeded.Token, decoded);

        Assert.True(
            test.Tokens.MatchesToken(
                decoded, registration.TokenHash));

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            seeded.Delivery.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Equal(seeded.Claim.LeaseId, stored.LeaseId);
        Assert.Equal(seeded.Claim.AttemptCount, stored.AttemptCount);
    }
}
