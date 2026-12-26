using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture
{
    public AccountPasskeyEnrollmentConcurrencyInterceptor
        PasskeyEnrollmentConcurrency =>
            _factory.PasskeyEnrollmentConcurrency;
}