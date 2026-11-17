using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationBoundaryTests
{
    [Fact]
    public async Task CsrfEndpoint_AnonymousRequest_ReturnsToken()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.GetAsync(
            "/api/auth/csrf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content
            .ReadFromJsonAsync<CsrfResponse>();

        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.Token));

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);
    }

    [Fact]
    public async Task Login_WithoutCsrfToken_ReturnsBadRequest()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = "nonexistent@example.com",
                Password = "InvalidPassword123!"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Me_AnonymousRequest_ReturnsUnauthorized()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    private sealed class CsrfResponse
    {
        public string Token { get; set; } = string.Empty;
    }

    [Fact]
    public async Task Login_ValidCsrf_InvalidCredentials_ReturnsUnauthorized()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

        using var csrfResponse = await client.GetAsync("/api/auth/csrf");

        Assert.Equal(HttpStatusCode.OK, csrfResponse.StatusCode);

        var csrf = await csrfResponse.Content
            .ReadFromJsonAsync<CsrfResponse>();

        Assert.NotNull(csrf);
        Assert.False(string.IsNullOrWhiteSpace(csrf.Token));

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Headers.Add("X-CSRF-TOKEN", csrf.Token);

        request.Content = JsonContent.Create(new
        {
            Email = "nonexistent@example.com",
            Password = "InvalidPassword123!"
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task Login_InvalidCsrfToken_ReturnsBadRequest()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

        using var csrfResponse = await client.GetAsync("/api/auth/csrf");

        Assert.Equal(HttpStatusCode.OK, csrfResponse.StatusCode);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Headers.Add(
            "X-CSRF-TOKEN",
            "invalid-antiforgery-token");

        request.Content = JsonContent.Create(new
        {
            Email = "nonexistent@example.com",
            Password = "InvalidPassword123!"
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}