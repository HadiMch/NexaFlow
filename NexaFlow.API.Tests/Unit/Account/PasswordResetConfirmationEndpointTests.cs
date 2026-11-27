using System.Reflection;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Controllers;
using NexaFlow.API.Extensions;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetConfirmationEndpointTests
{
    private static readonly Type ControllerType =
        typeof(AccountPasswordResetConfirmationController);

    private static MethodInfo Endpoint =>
        ControllerType.GetMethod(
            nameof(AccountPasswordResetConfirmationController
                .ConfirmPasswordReset))!;

    [Fact]
    public void Confirmation_AllowsAnonymousRecovery()
    {
        Assert.NotNull(
            Endpoint.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public void Confirmation_UsesExpectedPostRoute()
    {
        var controllerRoute = ControllerType
            .GetCustomAttribute<RouteAttribute>();

        var endpointRoute = Endpoint
            .GetCustomAttribute<HttpPostAttribute>();

        Assert.NotNull(controllerRoute);
        Assert.NotNull(endpointRoute);

        Assert.Equal(
            "api/account/password-reset",
            controllerRoute.Template);

        Assert.Equal("confirm", endpointRoute.Template);
    }

    [Fact]
    public void Confirmation_UsesDedicatedRateLimitPolicy()
    {
        var attribute = Endpoint
            .GetCustomAttribute<EnableRateLimitingAttribute>();

        Assert.NotNull(attribute);

        Assert.Equal(
            AccountRateLimitingExtensions
                .PasswordResetConfirmationPolicy,
            attribute.PolicyName);
    }

    [Fact]
    public void Confirmation_RestrictsRequestBodySize()
    {
        var attribute = Endpoint
            .GetCustomAttribute<RequestSizeLimitAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal<long?>(
            16384L,
            ((IRequestSizeLimitMetadata)attribute).MaxRequestBodySize);
    }

    [Fact]
    public void Confirmation_DisablesResponseCaching()
    {
        var attribute = ControllerType
            .GetCustomAttribute<ResponseCacheAttribute>();

        Assert.NotNull(attribute);
        Assert.True(attribute.NoStore);

        Assert.Equal(
            ResponseCacheLocation.None,
            attribute.Location);
    }
}
