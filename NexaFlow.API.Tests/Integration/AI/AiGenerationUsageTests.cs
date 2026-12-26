using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationUsageTests
{
    [Fact]
    public async Task AccountQuotaRejectsFurtherReservations()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        fixture.Settings.MaximumDailyGenerationsPerAccount = 1;

        Assert.True(await ReserveAsync(fixture));
        Assert.False(await ReserveAsync(fixture));

        Assert.Equal(1, await fixture.Db.Set<AiGenerationUsage>()
            .CountAsync(item =>
                item.UserId == fixture.Scope.UserId));
    }

    [Fact]
    public async Task WorkspaceQuotaRejectsFurtherReservations()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        fixture.Settings.MaximumDailyGenerationsPerWorkspace = 1;

        Assert.True(await ReserveAsync(fixture));
        Assert.False(await ReserveAsync(fixture));
    }

    [Fact]
    public async Task CompletionPersistsActualProviderUsage()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        Assert.True(await ReserveAsync(fixture));

        var usage = await fixture.Db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == fixture.Scope.UserId);

        var completion =
            new AiGenerationUsageCompletionService(
                fixture.Db, fixture.Clock);

        Assert.True(await completion.CompleteAsync(
            fixture.Scope,
            usage.LeaseId,
            "Completed",
            "test-model",
            120,
            80));

        var updated = await fixture.Db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .SingleAsync(item => item.Id == usage.Id);

        Assert.Equal("Completed", updated.Status);
        Assert.Equal(120, updated.PromptTokens);
        Assert.Equal(80, updated.CompletionTokens);
        Assert.Equal("test-model", updated.Model);
        Assert.NotNull(updated.CompletedAt);
    }

    [Fact]
    public async Task FailedGenerationStillConsumesQuota()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        fixture.Settings.MaximumDailyGenerationsPerAccount = 1;

        Assert.True(await ReserveAsync(fixture));

        var usage = await fixture.Db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == fixture.Scope.UserId);

        var completion =
            new AiGenerationUsageCompletionService(
                fixture.Db, fixture.Clock);

        Assert.True(await completion.CompleteAsync(
            fixture.Scope,
            usage.LeaseId,
            "Failed",
            null, null, null));

        Assert.False(await ReserveAsync(fixture));
    }

    private static Task<bool> ReserveAsync(
        AiConversationFixture fixture)
    {
        return new AiConversationMutationTransaction(fixture.Db)
            .ExecuteAsync(
                fixture.Scope,
                async () =>
                {
                    var reservation =
                        new AiGenerationUsageReservationService(
                            fixture.Db,
                            fixture.Clock,
                            fixture.Configuration);

                    var reserved =
                        await reservation.TryReserveAsync(
                            fixture.Scope,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            false,
                            CancellationToken.None);

                    if (reserved)
                    {
                        await fixture.Db.SaveChangesAsync();
                    }

                    return reserved;
                },
                false,
                CancellationToken.None);
    }
}
