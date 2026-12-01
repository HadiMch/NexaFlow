using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceInvitationIssuanceTestHelper
{
    public WorkspaceInvitationTokenService Tokens { get; } =
        new(new AccountVerificationTokenService());

    public WorkspaceInvitationTokenProtector Protector { get; }

    public WorkspaceInvitationIssuanceTestHelper()
    {
        Protector = new WorkspaceInvitationTokenProtector(
            new EphemeralDataProtectionProvider(),
            Tokens);
    }

    public WorkspaceInvitationIssuanceService CreateService(
        AppDbContext db,
        int maximumPending = 100,
        int cooldownMinutes = 5)
    {
        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationOptions
            {
                MaximumPendingPerWorkspace = maximumPending,
                ResendCooldownMinutes = cooldownMinutes
            });

        var recipients = new WorkspaceInvitationRecipientService(
            new UpperInvariantLookupNormalizer());

        var factory = new WorkspaceInvitationFactory(
            recipients,
            Tokens,
            options,
            TimeProvider.System);

        return new WorkspaceInvitationIssuanceService(
            db,
            recipients,
            factory,
            new WorkspaceInvitationEligibilityService(db),
            new WorkspaceInvitationOwnerLockService(db),
            new WorkspaceInvitationLimitService(db, options),
            new WorkspaceInvitationReplacementService(
                db,
                new WorkspaceInvitationDeliveryCancellationService(db)),
            new WorkspaceInvitationDeliveryWriter(
                db, Tokens, Protector, TimeProvider.System),
            TimeProvider.System);
    }
}
