using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Extensions;

public static class MultiAccountAuthenticationExtensions
{
    public static IServiceCollection AddMultiAccountAuthentication(
        this IServiceCollection services)
    {
        services.ConfigureApplicationCookie(options =>
        {
            options.CookieManager =
                new AccountSessionCookieManager();

            options.Events.OnValidatePrincipal =
                AccountSessionSelectedCookieValidator.ValidateAsync;

            options.SlidingExpiration = false;
        });

        services.Replace(
            ServiceDescriptor.Singleton<
                IAntiforgeryAdditionalDataProvider,
                AccountSessionAntiforgeryDataProvider>());

        return services;
    }
}
