using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace NexaFlow.API.Extensions;

public static class CookieCsrfProtectionExtensions
{
    public static IApplicationBuilder UseCookieCsrfProtection(
        this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var method = context.Request.Method;

            var isSafeMethod =
                HttpMethods.IsGet(method) ||
                HttpMethods.IsHead(method) ||
                HttpMethods.IsOptions(method) ||
                HttpMethods.IsTrace(method);

            if (isSafeMethod)
            {
                await next(context);
                return;
            }

            // Check whether the request uses an authenticated
            // ASP.NET Identity application cookie.
            var cookieAuthentication =
                await context.AuthenticateAsync(
                    IdentityConstants.ApplicationScheme);

            if (!cookieAuthentication.Succeeded)
            {
                // Anonymous requests are handled by authorization.
                // The public login endpoint validates CSRF itself.
                await next(context);
                return;
            }

            var antiforgery = context.RequestServices
                .GetRequiredService<IAntiforgery>();

            if (!await antiforgery.IsRequestValidAsync(context))
            {
                context.Response.StatusCode =
                    StatusCodes.Status400BadRequest;

                context.Response.Headers.CacheControl = "no-store";

                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Invalid or missing CSRF token."
                });

                return;
            }

            await next(context);
        });
    }
}