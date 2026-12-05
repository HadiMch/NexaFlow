using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Controllers;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationEndpointAvailabilityTests
{
    [Theory]
    [InlineData("register")]
    [InlineData("resend")]
    [InlineData("confirm")]
    public async Task DisabledEndpoint_ReturnsServiceUnavailable(
        string endpoint)
    {
        using var services =
            new ServiceCollection().BuildServiceProvider();

        var context = new DefaultHttpContext
        {
            RequestServices = services
        };

        var availability = CreateAvailability(false);

        var result = await ExecuteAsync(
            endpoint,
            context,
            availability,
            csrfValid: true);

        var response = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status503ServiceUnavailable,
            response.StatusCode);

        Assert.Equal(
            "no-store",
            context.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData("register")]
    [InlineData("resend")]
    [InlineData("confirm")]
    public async Task MissingCsrf_IsRejectedBeforeServiceResolution(
        string endpoint)
    {
        using var services =
            new ServiceCollection().BuildServiceProvider();

        var context = new DefaultHttpContext
        {
            RequestServices = services
        };

        var result = await ExecuteAsync(
            endpoint,
            context,
            CreateAvailability(true),
            csrfValid: false);

        Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(
            "no-store",
            context.Response.Headers.CacheControl.ToString());
    }

    private static AccountRegistrationAvailability CreateAvailability(
        bool enabled)
    {
        return new AccountRegistrationAvailability(
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = enabled
                }),
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = enabled
                }));
    }

    private static async Task<IActionResult> ExecuteAsync(
        string endpoint,
        HttpContext context,
        AccountRegistrationAvailability availability,
        bool csrfValid)
    {
        var antiforgery = new StubAntiforgery(csrfValid);

        var controllerContext = new ControllerContext
        {
            HttpContext = context
        };

        var registration = new AccountRegistrationController(
            antiforgery, availability)
        {
            ControllerContext = controllerContext
        };

        var confirmation =
            new AccountRegistrationConfirmationController(
                antiforgery, availability)
            {
                ControllerContext = controllerContext
            };

        return endpoint switch
        {
            "register" => await registration.Register(
                new RegisterRequestDto(),
                CancellationToken.None),

            "resend" => await registration.Resend(
                new ResendRegistrationVerificationDto(),
                CancellationToken.None),

            "confirm" => await confirmation.Confirm(
                new ConfirmRegistrationRequestDto(),
                CancellationToken.None),

            _ => throw new ArgumentOutOfRangeException(
                nameof(endpoint))
        };
    }

    private sealed class StubAntiforgery(bool valid)
        : IAntiforgery
    {
        public Task<bool> IsRequestValidAsync(
            HttpContext httpContext)
        {
            return Task.FromResult(valid);
        }

        public Task ValidateRequestAsync(
            HttpContext httpContext)
        {
            return valid
                ? Task.CompletedTask
                : Task.FromException(
                    new AntiforgeryValidationException(
                        "Invalid synthetic CSRF token."));
        }

        public AntiforgeryTokenSet GetAndStoreTokens(
            HttpContext httpContext)
        {
            throw new NotSupportedException();
        }

        public AntiforgeryTokenSet GetTokens(
            HttpContext httpContext)
        {
            throw new NotSupportedException();
        }

        public void SetCookieTokenAndHeader(
            HttpContext httpContext)
        {
            throw new NotSupportedException();
        }
    }
}
