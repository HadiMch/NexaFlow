using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Extensions;

public static class ExternalAuthenticationCookieExtensions
{
    public static IServiceCollection AddExternalAuthenticationCookie(
        this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddCookie(
                ExternalAuthenticationSchemes.TemporaryCookie,
                options =>
                {
                    options.Cookie.Name =
                        "__Host-NexaFlow.External";

                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy =
                        CookieSecurePolicy.Always;

                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.Path = "/";
                    options.Cookie.IsEssential = true;

                    options.ExpireTimeSpan =
                        ExternalAuthenticationSecurity.CompletionLifetime;

                    options.SlidingExpiration = false;
                    options.Events.OnSigningIn = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("NexaFlow.ExternalAuthentication.Cookie");

                        LogPrincipalSnapshot(
                            logger,
                            "COOKIE-01-SIGNING-IN",
                            context.Principal);

                        return Task.CompletedTask;
                    };

                    options.Events.OnValidatePrincipal = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("NexaFlow.ExternalAuthentication.Cookie");

                        LogPrincipalSnapshot(
                            logger,
                            "COOKIE-02-VALIDATE-PRINCIPAL",
                            context.Principal);

                        return Task.CompletedTask;
                    };


                    options.Events.OnRedirectToLogin = context =>
                    {
                        context.Response.StatusCode =
                            StatusCodes.Status401Unauthorized;

                        return Task.CompletedTask;
                    };

                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        context.Response.StatusCode =
                            StatusCodes.Status403Forbidden;

                        return Task.CompletedTask;
                    };
                });

        return services;
    }
    private static void LogPrincipalSnapshot(
        ILogger logger,
        string stage,
        ClaimsPrincipal? principal)
    {
        var identities = principal?.Identities.ToArray()
            ?? Array.Empty<ClaimsIdentity>();

        logger.LogInformation(
            "[ExternalAuth][{Stage}] Principal snapshot. HasPrincipal={HasPrincipal}; IdentityCount={IdentityCount}; AuthenticatedIdentityCount={AuthenticatedIdentityCount}",
            stage,
            principal is not null,
            identities.Length,
            identities.Count(identity => identity.IsAuthenticated));

        for (var i = 0; i < identities.Length; i++)
        {
            var identity = identities[i];

            logger.LogInformation(
                "[ExternalAuth][{Stage}] Identity snapshot. Index={Index}; Authenticated={Authenticated}; AuthenticationType={AuthenticationType}; HasIssuer={HasIssuer}; HasSubject={HasSubject}; ClaimTypes={ClaimTypes}",
                stage,
                i,
                identity.IsAuthenticated,
                identity.AuthenticationType,
                identity.FindFirst("iss") is not null,
                identity.FindFirst("sub") is not null,
                string.Join(
                    ",",
                    identity.Claims
                        .Select(claim => claim.Type)
                        .Distinct()));
        }
    }
}
