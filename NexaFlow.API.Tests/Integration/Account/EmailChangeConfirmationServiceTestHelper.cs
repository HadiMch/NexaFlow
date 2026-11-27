using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class EmailChangeConfirmationServiceTestHelper
{
    internal static EmailChangeConfirmationService CreateService(
        AuthenticationTestFixture fixture,
        TimeProvider? timeProvider = null)
    {
        var clock = timeProvider ?? TimeProvider.System;

        var tokenService =
            new AccountVerificationTokenService();

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture, clock);

        var consumer = new EmailChangeRequestConsumer(
            fixture.Db,
            clock);

        var updater = new EmailChangeIdentityUpdater(
            fixture.Db,
            fixture.Users,
            tokenService);

        var outboxWriter =
            new AccountSecurityNotificationOutboxWriter(
                fixture.Db,
                clock);

        var invalidation =
            new AccountVerificationInvalidationService(
                fixture.Db,
                clock);

        return new EmailChangeConfirmationService(
            fixture.Db,
            validator,
            consumer,
            updater,
            outboxWriter,
            invalidation);
    }

    internal static ConfirmEmailChangeDto CreateConfirmation(
        Guid requestId,
        string token)
    {
        return new ConfirmEmailChangeDto
        {
            RequestId = requestId.ToString(),
            Token = token
        };
    }
}