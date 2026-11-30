using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountProductionRegistrationTests
{
    [Fact]
    public void ProductionRegistration_UsesMultiAccountCookieManager()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        var options = factory.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);

        Assert.IsType<AccountSessionCookieManager>(
            options.CookieManager);
    }

    [Fact]
    public void ProductionRegistration_UsesSessionBoundAntiforgeryProvider()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        var provider = factory.Services
            .GetRequiredService<IAntiforgeryAdditionalDataProvider>();

        Assert.IsType<AccountSessionAntiforgeryDataProvider>(
            provider);
    }
}
