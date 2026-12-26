using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed record ExternalAuthenticationTestCookieRequest(
    Guid OperationId,
    string BrowserBinding,
    string ProtectedTicket,
    string Issuer,
    string Subject,
    DateTimeOffset ExpiresAt);

public sealed class ExternalAuthenticationTestStartupFilter : IStartupFilter
{
    private const string Endpoint =
        "/__test/external-authentication/temporary-cookie";

    public Action<IApplicationBuilder> Configure(
        Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(async (context, nextRequest) =>
            {
                if (context.Request.Path.Value != Endpoint)
                {
                    await nextRequest();
                    return;
                }

                if (!HttpMethods.IsPost(context.Request.Method))
                {
                    context.Response.StatusCode =
                        StatusCodes.Status405MethodNotAllowed;
                    return;
                }

                var request = await context.Request.ReadFromJsonAsync<
                    ExternalAuthenticationTestCookieRequest>(
                        cancellationToken: context.RequestAborted);

                if (request is null ||
                    request.OperationId == Guid.Empty ||
                    string.IsNullOrWhiteSpace(request.BrowserBinding) ||
                    string.IsNullOrWhiteSpace(request.ProtectedTicket) ||
                    string.IsNullOrWhiteSpace(request.Issuer) ||
                    string.IsNullOrWhiteSpace(request.Subject) ||
                    request.ExpiresAt <= DateTimeOffset.UtcNow)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status400BadRequest;
                    return;
                }

                var properties = new AuthenticationProperties();

                properties.Items[
                    ExternalAuthenticationCookieNames.StartTicketProperty] =
                        request.ProtectedTicket;

                var identity = new ClaimsIdentity(
                [
                    new Claim("iss", request.Issuer),
                    new Claim("sub", request.Subject)
                ],
                "NexaFlow.External.Test");

                context.Response.Cookies.Append(
                    ExternalAuthenticationCookieNames.BrowserBinding(
                        request.OperationId),
                    request.BrowserBinding,
                    ExternalAuthenticationCookieNames.BindingOptions(
                        request.ExpiresAt));

                await context.SignInAsync(
                    ExternalAuthenticationSchemes.TemporaryCookie,
                    new ClaimsPrincipal(identity),
                    properties);

                context.Response.StatusCode =
                    StatusCodes.Status204NoContent;
            });

            next(app);
        };
    }
}
