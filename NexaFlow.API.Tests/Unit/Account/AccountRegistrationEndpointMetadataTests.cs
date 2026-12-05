using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Controllers;
using NexaFlow.API.Extensions;
using System.Reflection;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationEndpointMetadataTests
{
    [Theory]
    [InlineData(typeof(AccountRegistrationController))]
    [InlineData(typeof(AccountRegistrationConfirmationController))]
    public void RegistrationController_HasRequiredSecurityMetadata(
        Type controller)
    {
        Assert.NotNull(
            controller.GetCustomAttribute<ApiControllerAttribute>());

        Assert.NotNull(
            controller.GetCustomAttribute<AllowAnonymousAttribute>());

        var route =
            controller.GetCustomAttribute<RouteAttribute>();

        Assert.NotNull(route);
        Assert.Equal("api/auth/register", route.Template);

        var cache =
            controller.GetCustomAttribute<ResponseCacheAttribute>();

        Assert.NotNull(cache);
        Assert.True(cache.NoStore);
        Assert.Equal(ResponseCacheLocation.None, cache.Location);
    }

    [Theory]
    [InlineData(
        typeof(AccountRegistrationController),
        "Register",
        null,
        AccountRateLimitingExtensions.RegistrationSubmissionPolicy,
        16384)]
    [InlineData(
        typeof(AccountRegistrationController),
        "Resend",
        "resend",
        AccountRateLimitingExtensions.RegistrationResendPolicy,
        4096)]
    [InlineData(
        typeof(AccountRegistrationConfirmationController),
        "Confirm",
        "confirm",
        AccountRateLimitingExtensions.RegistrationConfirmationPolicy,
        16384)]
    public void RegistrationAction_HasRequiredSecurityMetadata(
        Type controller,
        string methodName,
        string? route,
        string policy,
        long maximumSize)
    {
        var method = controller.GetMethod(methodName);

        Assert.NotNull(method);

        var post = method.GetCustomAttribute<HttpPostAttribute>();

        Assert.NotNull(post);
        Assert.Equal(route, post.Template);

        var limiter =
            method.GetCustomAttribute<EnableRateLimitingAttribute>();

        Assert.NotNull(limiter);
        Assert.Equal(policy, limiter.PolicyName);

        var size =
            method.GetCustomAttribute<RequestSizeLimitAttribute>();

        Assert.NotNull(size);
        Assert.Equal<long?>(
            maximumSize,
            ((Microsoft.AspNetCore.Http.Metadata.IRequestSizeLimitMetadata)
                size).MaxRequestBodySize);
    }
}
