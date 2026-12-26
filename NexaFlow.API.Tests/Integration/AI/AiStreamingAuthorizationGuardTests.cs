using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingAuthorizationGuardTests
{
    [Fact]
    public async Task ForcedValidationRejectsRevokedSession()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation =
            await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(conversation);

        var now = DateTime.UtcNow;

        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = fixture.Scope.UserId,
            CreatedAt = now.AddMinutes(-5),
            LastSeenAt = now,
            ExpiresAt = now.AddHours(1)
        };

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        var guard = new AiStreamingAuthorizationGuard(
            new AiConversationStreamingAuthorizationService(
                fixture.Db),
            fixture.Scope,
            conversation.Id,
            TimeProvider.System,
            new AiStreamingSessionAuthorizationService(
                fixture.Db, TimeProvider.System),
            session.Id);

        await guard.ValidateAsync(
            CancellationToken.None, force: true);

        await fixture.Db.AccountSessions
            .Where(item => item.Id == session.Id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(
                    item => item.RevokedAt,
                    (DateTime?)DateTime.UtcNow)
                .SetProperty(
                    item => item.RevocationReason,
                    "TestRevocation"));

        await Assert.ThrowsAsync<
            AiStreamingAuthorizationException>(
            () => guard.ValidateAsync(
                CancellationToken.None,
                force: true));
    }
}
