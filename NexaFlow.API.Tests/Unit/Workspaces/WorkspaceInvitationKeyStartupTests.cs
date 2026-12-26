using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationKeyStartupTests
{
    [Fact]
    public async Task DisabledDelivery_DoesNotResolveEncryptionProvider()
    {
        var registrations = new ServiceCollection();

        var resolutions = 0;

        registrations.AddSingleton<WorkspaceInvitationKeyProvider>(
            _ =>
            {
                resolutions++;

                throw new InvalidOperationException(
                    "Encryption unavailable.");
            });

        using var services =
            registrations.BuildServiceProvider();

        var validator = new WorkspaceInvitationKeyStartupValidator(
            services,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    Enabled = false
                }));

        await validator.StartAsync(CancellationToken.None);

        Assert.Equal(0, resolutions);
    }

    [Fact]
    public async Task EnabledDelivery_RequiresEncryptionProvider()
    {
        var registrations = new ServiceCollection();

        registrations.AddSingleton<WorkspaceInvitationKeyProvider>(
            _ => throw new InvalidOperationException(
                "Encryption unavailable."));

        using var services =
            registrations.BuildServiceProvider();

        var validator = new WorkspaceInvitationKeyStartupValidator(
            services,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    Enabled = true
                }));

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await validator.StartAsync(
                    CancellationToken.None));
    }

    [Fact]
    public async Task EnabledDelivery_RejectsMissingProviderRegistration()
    {
        using var services =
            new ServiceCollection().BuildServiceProvider();

        var validator = new WorkspaceInvitationKeyStartupValidator(
            services,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    Enabled = true
                }));

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await validator.StartAsync(
                    CancellationToken.None));
    }

    [Fact]
    public async Task CancelledStartup_DoesNotInitializeEncryption()
    {
        using var services =
            new ServiceCollection().BuildServiceProvider();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var validator = new WorkspaceInvitationKeyStartupValidator(
            services,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    Enabled = true
                }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
                await validator.StartAsync(cancellation.Token));
    }

    [Fact]
    public async Task StartingPhase_RejectsUnavailableEncryption()
    {
        var registrations = new ServiceCollection();

        registrations.AddSingleton<WorkspaceInvitationKeyProvider>(
            _ => throw new InvalidOperationException(
                "Encryption unavailable."));

        using var services =
            registrations.BuildServiceProvider();

        var validator = new WorkspaceInvitationKeyStartupValidator(
            services,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    Enabled = true
                }));

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await validator.StartingAsync(
                CancellationToken.None));
    }

}
