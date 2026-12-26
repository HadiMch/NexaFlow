using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingSessionAuthorizationTests
{
    [Fact]
    public async Task EmptySession_IsRejected()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db,
                TimeProvider.System);

        Assert.False(await service.IsAuthorizedAsync(
            Guid.Empty,
            fixture.Scope.UserId));
    }

    [Fact]
    public async Task UnknownSession_IsRejected()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db,
                TimeProvider.System);

        Assert.False(await service.IsAuthorizedAsync(
            Guid.NewGuid(),
            fixture.Scope.UserId));
    }

    [Fact]
    public async Task MissingAccountIdentity_IsRejected()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db,
                TimeProvider.System);

        Assert.False(await service.IsAuthorizedAsync(
            Guid.NewGuid(),
            string.Empty));
    }
}
