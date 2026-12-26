using System.Reflection;
using NexaFlow.API.DTOs.Passkeys;

namespace NexaFlow.API.Tests.Unit.Passkeys;

public sealed class AccountPasskeyPersistenceContractTests
{
    [Fact]
    public void Completion_DoesNotExposePersistenceOverride()
    {
        var properties = typeof(AccountPasskeyAuthenticationRequest)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(
            new[] { "AssertionResponse", "CeremonyId" },
            properties);
    }

    [Fact]
    public void AuthenticationOptions_DefaultToTemporarySession()
    {
        var request = new AccountPasskeyAuthenticationOptionsRequest();

        Assert.False(request.RememberMe);
    }

    [Fact]
    public void AuthenticationOptions_AllowExplicitPersistence()
    {
        var request = new AccountPasskeyAuthenticationOptionsRequest
        {
            RememberMe = true
        };

        Assert.True(request.RememberMe);
    }
}
