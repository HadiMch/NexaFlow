using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationDeliveryWriterTestHelper
{
    public AccountRegistrationTokenService Tokens { get; } =
        new(new AccountVerificationTokenService());

    public AccountRegistrationTokenProtector Protector { get; }

    public AccountRegistrationDeliveryWriterTestHelper()
    {
        Protector = new AccountRegistrationTokenProtector(
            new EphemeralDataProtectionProvider(),
            Tokens);
    }

    public AccountRegistrationDeliveryWriter CreateWriter(
        AppDbContext db)
    {
        return new AccountRegistrationDeliveryWriter(
            db,
            Tokens,
            Protector,
            TimeProvider.System);
    }

    public string AssignToken(
        PendingAccountRegistration registration)
    {
        var token = Tokens.GenerateToken();

        registration.TokenHash = Tokens.HashToken(token);

        return token;
    }
}
