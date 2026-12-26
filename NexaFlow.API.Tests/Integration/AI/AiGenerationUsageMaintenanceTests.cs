using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationUsageMaintenanceTests
{
    [Fact]
    public async Task RecoversAbandonedReservationsOnly()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var now = fixture.Clock.GetUtcNow().UtcDateTime;

        var abandoned = CreateUsage(
            fixture, now.AddMinutes(-20), "Reserved");

        var active = CreateUsage(
            fixture, now.AddMinutes(-1), "Reserved");

        var completed = CreateUsage(
            fixture, now.AddMinutes(-30), "Completed");

        fixture.Db.Set<AiGenerationUsage>()
            .AddRange(abandoned, active, completed);

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var maintenance =
            new AiGenerationUsageMaintenanceService(
                fixture.Db, fixture.Clock);

        await maintenance.RecoverAsync();

        var rows = await fixture.Db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .Where(item => item.UserId == fixture.Scope.UserId)
            .ToListAsync();

        var recovered = rows.Single(
            item => item.Id == abandoned.Id);

        Assert.Equal("Failed", recovered.Status);
        Assert.NotNull(recovered.CompletedAt);
        Assert.Null(recovered.PromptTokens);
        Assert.Null(recovered.CompletionTokens);

        Assert.Equal("Reserved", rows.Single(
            item => item.Id == active.Id).Status);

        Assert.Equal("Completed", rows.Single(
            item => item.Id == completed.Id).Status);
    }

    [Fact]
    public async Task PurgesExpiredCompletedUsageOnly()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var now = fixture.Clock.GetUtcNow().UtcDateTime;

        var expired = CreateUsage(
            fixture, now.AddDays(-100), "Completed");

        var recent = CreateUsage(
            fixture, now.AddDays(-10), "Completed");

        var reserved = CreateUsage(
            fixture, now.AddDays(-100), "Reserved");

        fixture.Db.Set<AiGenerationUsage>()
            .AddRange(expired, recent, reserved);

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var maintenance =
            new AiGenerationUsageMaintenanceService(
                fixture.Db, fixture.Clock);

        await maintenance.PurgeAsync();

        var ids = await fixture.Db.Set<AiGenerationUsage>()
            .Where(item => item.UserId == fixture.Scope.UserId)
            .Select(item => item.Id)
            .ToListAsync();

        Assert.DoesNotContain(expired.Id, ids);
        Assert.Contains(recent.Id, ids);
        Assert.Contains(reserved.Id, ids);
    }

    private static AiGenerationUsage CreateUsage(
        AiConversationFixture fixture,
        DateTime startedAt,
        string status)
    {
        return new AiGenerationUsage
        {
            UserId = fixture.Scope.UserId,
            WorkspaceId = fixture.Scope.WorkspaceId,
            ConversationId = Guid.NewGuid(),
            RequestId = Guid.NewGuid(),
            LeaseId = Guid.NewGuid(),
            StartedAt = startedAt,
            Status = status,
            CompletedAt = status == "Reserved"
                ? null
                : startedAt.AddSeconds(5)
        };
    }
}
