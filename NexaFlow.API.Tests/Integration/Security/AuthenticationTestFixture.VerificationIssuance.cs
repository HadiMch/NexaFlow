using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture
{
    public VerificationIssuanceConcurrencyInterceptor
        VerificationIssuanceConcurrency =>
            _factory.VerificationIssuanceConcurrency;
}
