
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture
{
    public void SelectWorkspace(Guid workspaceId)
    {
        Client.DefaultRequestHeaders.Remove("X-Workspace-Id");

        Client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            workspaceId.ToString());
    }

    public async Task<string> GetCsrfAsync()
    {
        using var response =
            await Client.GetAsync("/api/auth/csrf");

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"GET /api/auth/csrf returned {(int)response.StatusCode} ({response.StatusCode}). Response: {responseBody}");

        var result = await response.Content
            .ReadFromJsonAsync<CsrfResponse>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));

        return result.Token;
    }

    public async Task<HttpResponseMessage> LoginAsync(
        string csrfToken,
        string email,
        string password = Password,
        bool? rememberMe = null)
    {
        var response = await PostWithCsrfAsync(
            "/api/auth/login",
            csrfToken,
            rememberMe.HasValue
                ? (object)new
                {
                    Email = email,
                    Password = password,
                    RememberMe = rememberMe.Value
                }
                : new
                {
                    Email = email,
                    Password = password
                });

        if (response.StatusCode == HttpStatusCode.OK)
        {
            var responseBody = await response.Content
                .ReadAsStringAsync();

            var authenticatedUser = System.Text.Json.JsonSerializer
                .Deserialize<NexaFlow.API.DTOs.Auth.AuthenticatedUserDto>(
                    responseBody,
                    new System.Text.Json.JsonSerializerOptions(
                        System.Text.Json.JsonSerializerDefaults.Web));

            Assert.NotNull(authenticatedUser);

            SelectSession(authenticatedUser.SessionId);
        }

        return response;
    }

    public async Task<HttpResponseMessage> PostWithCsrfAsync(
        string endpoint,
        string csrfToken,
        object? body = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);

        request.Headers.Add(
            "X-CSRF-TOKEN",
            csrfToken);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }
}
