using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationProvidersEndpointTests
{
    [Fact]
    public async Task Providers_ReturnsAvailabilityWithoutCaching()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/auth/external/providers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.True(json.RootElement.TryGetProperty(
            "google", out var google));

        Assert.True(json.RootElement.TryGetProperty(
            "microsoft", out var microsoft));

        Assert.Equal(JsonValueKind.False, google.ValueKind);
        Assert.Equal(JsonValueKind.False, microsoft.ValueKind);
    }

    [Theory]
    [InlineData("google")]
    [InlineData("microsoft")]
    public async Task Start_RejectsDisabledProviderWithoutCreatingOperation(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var before = await fixture.Db.ExternalAuthenticationOperations
            .AsNoTracking()
            .CountAsync();

        using var response = await fixture.Client.GetAsync(
            $"/api/auth/external/{provider}/start");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var after = await fixture.Db.ExternalAuthenticationOperations
            .AsNoTracking()
            .CountAsync();

        Assert.Equal(before, after);
    }
}
