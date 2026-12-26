using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture
{
    public AccountPasskeyRevocationConcurrencyInterceptor
        PasskeyRevocationConcurrency =>
            _factory.PasskeyRevocationConcurrency;
}