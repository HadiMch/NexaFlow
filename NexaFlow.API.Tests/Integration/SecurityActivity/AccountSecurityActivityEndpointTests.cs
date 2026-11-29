using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.SecurityActivity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSecurityActivityEndpointTests
{
    private const string Endpoint =
        "/api/account/security-activity";

    [Fact]
    public async Task List_RejectsAnonymousRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var response = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyAuthenticatedAccountEvents()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("activity-owner");
        var other = await fixture.CreateUserAsync("activity-foreign");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var ownEvent = writer.Add(
            owner.Id,
            AccountSecurityEventType.PasswordChanged);

        var foreignEvent = writer.Add(
            other.Id,
            AccountSecurityEventType.EmailChanged);

        await db.SaveChangesAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, owner.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var result = await response.Content
            .ReadFromJsonAsync<AccountSecurityEventPageDto>();

        Assert.NotNull(result);

        Assert.Contains(
            result.Items,
            item => item.Id == ownEvent.Id);

        Assert.DoesNotContain(
            result.Items,
            item => item.Id == foreignEvent.Id);

        Assert.Contains(
            result.Items,
            item => item.Type == "SignInSucceeded");
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(101, 20)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 51)]
    public async Task List_RejectsInvalidPagination(
        int page,
        int pageSize)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "activity-pagination");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.GetAsync(
            $"{Endpoint}?page={page}&pageSize={pageSize}");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task List_AcceptsMaximumPageSize()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-max-size");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        for (var index = 0; index < 55; index++)
        {
            writer.Add(
                user.Id,
                AccountSecurityEventType.SignInFailed);
        }

        await db.SaveChangesAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var result = await fixture.Client
            .GetFromJsonAsync<AccountSecurityEventPageDto>(
                $"{Endpoint}?page=1&pageSize=50");

        Assert.NotNull(result);
        Assert.Equal(50, result.Items.Count);
        Assert.True(result.HasMore);
        Assert.Equal(50, result.PageSize);
    }

    [Fact]
    public async Task List_AcceptsMaximumPageNumber()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-max-page");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.GetAsync(
            $"{Endpoint}?page=100&pageSize=20");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AccountSecurityEventPageDto>();

        Assert.NotNull(result);
        Assert.Equal(100, result.Page);
        Assert.Empty(result.Items);
        Assert.False(result.HasMore);
    }

    [Fact]
    public async Task List_UsesStableOrderingForIdenticalTimestamps()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-order");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var timestamp = DateTime.UtcNow;

        var created = new List<AccountSecurityEvent>();

        for (var index = 0; index < 5; index++)
        {
            var item = writer.Add(
                user.Id,
                AccountSecurityEventType.SignInFailed);

            item.OccurredAt = timestamp;
            created.Add(item);
        }

        await db.SaveChangesAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var result = await fixture.Client
            .GetFromJsonAsync<AccountSecurityEventPageDto>(
                $"{Endpoint}?page=1&pageSize=20");

        Assert.NotNull(result);

        var expectedIds = created
            .OrderByDescending(item => item.Id)
            .Select(item => item.Id);

                var expectedIdArray = expectedIds.ToArray();

        var createdIds = created
            .Select(item => item.Id)
            .ToHashSet();

        var actualIds = result.Items
            .Where(item => createdIds.Contains(item.Id))
            .Select(item => item.Id)
            .ToArray();

        Assert.Equal(expectedIdArray, actualIds);
        Assert.Equal(created.Count, actualIds.Length);
    }
    [Fact]
    public async Task List_ReturnsBoundedPagesWithoutDuplicateEvents()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-pages");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        for (var index = 0; index < 5; index++)
        {
            writer.Add(
                user.Id,
                AccountSecurityEventType.SignInFailed);
        }

        await db.SaveChangesAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var first = await fixture.Client
            .GetFromJsonAsync<AccountSecurityEventPageDto>(
                $"{Endpoint}?page=1&pageSize=3");

        var second = await fixture.Client
            .GetFromJsonAsync<AccountSecurityEventPageDto>(
                $"{Endpoint}?page=2&pageSize=3");

        Assert.NotNull(first);
        Assert.NotNull(second);

        Assert.Equal(3, first.Items.Count);
        Assert.Equal(3, second.Items.Count);

        Assert.True(first.HasMore);
        Assert.False(second.HasMore);

        Assert.Empty(first.Items.Select(item => item.Id)
            .Intersect(second.Items.Select(item => item.Id)));
    }
}
