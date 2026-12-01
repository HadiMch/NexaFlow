using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryProcessor(
    WorkspaceInvitationDeliveryClaimService claims,
    WorkspaceInvitationDeliveryPreparationService preparation,
    WorkspaceInvitationDeliveryEligibilityService eligibility,
    WorkspaceInvitationDeliveryCompletionService completion,
    WorkspaceInvitationDeliveryFailureService failures,
    IEmailSender sender,
    TimeProvider timeProvider,
    ILogger<WorkspaceInvitationDeliveryProcessor> logger)
{
    public async Task<WorkspaceInvitationDeliveryProcessingResult>
        ProcessNextAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var claim = await claims.ClaimNextAsync(ct);

        if (claim is null)
        {
            return WorkspaceInvitationDeliveryProcessingResult.NoDelivery;
        }

        var prepared = await preparation.PrepareAsync(claim, ct);

        if (prepared.Result ==
            WorkspaceInvitationDeliveryPreparationResult.LeaseUnavailable)
        {
            return WorkspaceInvitationDeliveryProcessingResult.LeaseLost;
        }

        if (prepared.Result !=
                WorkspaceInvitationDeliveryPreparationResult.Ready ||
            prepared.Message is null ||
            prepared.ExpiresAt is null)
        {
            var result = prepared.Result switch
            {
                WorkspaceInvitationDeliveryPreparationResult
                    .InvitationIneligible =>
                    WorkspaceInvitationDeliveryProcessingResult
                        .InvitationIneligible,

                WorkspaceInvitationDeliveryPreparationResult
                    .InvalidProtectedToken =>
                    WorkspaceInvitationDeliveryProcessingResult
                        .InvalidProtectedToken,

                _ => WorkspaceInvitationDeliveryProcessingResult
                    .InvalidMessage
            };

            return await RecordFailureAsync(
                claim, true, result, ct);
        }

        if (!await eligibility.IsEligibleAsync(
                claim.DeliveryId, claim.LeaseId, ct))
        {
            return await RecordFailureAsync(
                claim,
                true,
                WorkspaceInvitationDeliveryProcessingResult
                    .InvitationIneligible,
                ct);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var leaseBudget = claim.LeaseExpiresAt - now -
            TimeSpan.FromSeconds(30);

        var invitationBudget = prepared.ExpiresAt.Value - now;

        var budget = leaseBudget < invitationBudget
            ? leaseBudget
            : invitationBudget;

        if (budget <= TimeSpan.Zero)
        {
            return await RecordFailureAsync(
                claim,
                false,
                WorkspaceInvitationDeliveryProcessingResult
                    .DeliveryFailed,
                ct);
        }

        try
        {
            using var deadline =
                new CancellationTokenSource(budget, timeProvider);

            using var cancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    ct, deadline.Token);

            await sender.SendAsync(
                prepared.Message,
                cancellation.Token);
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (EmailDeliveryException)
        {
            return await RecordFailureAsync(
                claim,
                false,
                WorkspaceInvitationDeliveryProcessingResult
                    .DeliveryFailed,
                ct);
        }
        catch (OperationCanceledException)
        {
            return await RecordFailureAsync(
                claim,
                false,
                WorkspaceInvitationDeliveryProcessingResult
                    .DeliveryFailed,
                ct);
        }

        using var finalizationTimeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(15),
                timeProvider);

        var delivered = await completion.CompleteAsync(
            claim.DeliveryId,
            claim.LeaseId,
            finalizationTimeout.Token);

        if (!delivered)
        {
            logger.LogWarning(
                "Invitation delivery completed without an owned lease.");
        }

        return delivered
            ? WorkspaceInvitationDeliveryProcessingResult.Delivered
            : WorkspaceInvitationDeliveryProcessingResult.LeaseLost;
    }

    private async Task<WorkspaceInvitationDeliveryProcessingResult>
        RecordFailureAsync(
            WorkspaceInvitationDeliveryClaim claim,
            bool permanent,
            WorkspaceInvitationDeliveryProcessingResult result,
            CancellationToken ct)
    {
        logger.LogWarning(
            "Workspace invitation delivery could not be completed.");

        var updated = await failures.FailAsync(
            claim.DeliveryId,
            claim.LeaseId,
            permanent,
            ct);

        return updated
            ? result
            : WorkspaceInvitationDeliveryProcessingResult.LeaseLost;
    }
}
