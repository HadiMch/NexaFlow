using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiConversationHttpManagementTests
{
    private const string Endpoint =
        "/api/ai-assistant/conversations";

    private static async Task<string> GetCsrfAsync(
        HttpClient client)
    {
        using var response = await client.GetAsync(
            "/api/auth/csrf");

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"HTTP {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var token = json.RootElement
            .GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        return token!;
    }

    [Fact]
    public async Task AuthorizedMember_ManagesConversation()
    {
        await using var fixture =
            await AiConversationSessionFixture.CreateAsync();

        var client = fixture.Client;

        var csrf = await GetCsrfAsync(client);

        client.DefaultRequestHeaders.Add(
            "X-CSRF-TOKEN", csrf);

        using var create = await client.PostAsync(
            Endpoint, null);

        Assert.True(
            create.StatusCode == HttpStatusCode.Created,
            $"Creation returned {(int)create.StatusCode}: {await create.Content.ReadAsStringAsync()}");

        var created = await create.Content
            .ReadFromJsonAsync<AiConversationSummaryDto>();

        Assert.NotNull(created);

        using var rename = await client.PutAsJsonAsync(
            $"{Endpoint}/{created.Id}/title",
            new { title = "Inventory intelligence" });

        Assert.Equal(
            HttpStatusCode.NoContent,
            rename.StatusCode);

        using var detailResponse = await client.GetAsync(
            $"{Endpoint}/{created.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            detailResponse.StatusCode);

        var detail = await detailResponse.Content
            .ReadFromJsonAsync<AiConversationDetailDto>();

        Assert.NotNull(detail);
        Assert.Equal("Inventory intelligence", detail.Title);
        Assert.Empty(detail.Messages);

        using var search = await client.GetAsync(
            Endpoint + "?search=INVENTORY");

        Assert.Equal(HttpStatusCode.OK, search.StatusCode);

        var page = await search.Content
            .ReadFromJsonAsync<AiConversationPageDto>();

        Assert.NotNull(page);

        Assert.Equal(
            created.Id,
            Assert.Single(page.Items).Id);

        var stored = await fixture.Authentication.Db.AiConversations
            .AsNoTracking()
            .SingleAsync(item => item.Id == created.Id);

        Assert.NotEqual(detail.Title, stored.Title);

        using var delete = await client.DeleteAsync(
            $"{Endpoint}/{created.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            delete.StatusCode);

        using var missing = await client.GetAsync(
            $"{Endpoint}/{created.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            missing.StatusCode);
    }
}
