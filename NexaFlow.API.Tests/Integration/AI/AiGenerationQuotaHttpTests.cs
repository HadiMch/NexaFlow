using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationQuotaHttpTests
{
    [Fact]
    public async Task LegacyEndpointRejectsExhaustedAccountQuota()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync(enableHttp: true);

        var now = fixture.Clock.GetUtcNow().UtcDateTime;

        var records = Enumerable.Range(0, 100)
            .Select(_ => new AiGenerationUsage
            {
                UserId = fixture.Scope.UserId,
                WorkspaceId = fixture.Scope.WorkspaceId,
                ConversationId = Guid.Empty,
                RequestId = Guid.NewGuid(),
                LeaseId = Guid.NewGuid(),
                StartedAt = now,
                CompletedAt = now,
                Status = "Completed"
            });

        fixture.Db.Set<AiGenerationUsage>().AddRange(records);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        using var client = fixture.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/ai-assistant/chat",
            new
            {
                message = "Quota verification",
                history = Array.Empty<object>()
            });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("daily_quota_exceeded", body);

        Assert.Equal(100,
            await fixture.Db.Set<AiGenerationUsage>()
                .CountAsync(item =>
                    item.UserId == fixture.Scope.UserId));
    }
}
