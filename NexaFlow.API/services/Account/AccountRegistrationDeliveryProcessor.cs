using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryProcessor(
    AccountRegistrationDeliveryClaimService claims,
    AccountRegistrationDeliveryPreparationService preparation,
    AccountRegistrationDeliveryEligibilityService eligibility,
    AccountRegistrationDeliveryCompletionService completion,
    AccountRegistrationDeliveryFailureService failures,
    IEmailSender sender,
    TimeProvider timeProvider,
    ILogger<AccountRegistrationDeliveryProcessor> logger)
{
    public async Task<AccountRegistrationDeliveryProcessingResult>
        ProcessNextAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var claim = await claims.ClaimNextAsync(ct);

        if (claim is null)
        {
            return AccountRegistrationDeliveryProcessingResult.NoDelivery;
        }

        var prepared = await preparation.PrepareAsync(claim, ct);

        if (prepared.Result ==
            AccountRegistrationDeliveryPreparationResult.LeaseUnavailable)
        {
            return AccountRegistrationDeliveryProcessingResult.LeaseLost;
        }

        if (prepared.Result !=
                AccountRegistrationDeliveryPreparationResult.Ready ||
            prepared.Message is null ||
            prepared.ExpiresAt is null)
        {
            var result = prepared.Result switch
            {
                AccountRegistrationDeliveryPreparationResult
                    .RegistrationIneligible =>
                    AccountRegistrationDeliveryProcessingResult
                        .RegistrationIneligible,

                AccountRegistrationDeliveryPreparationResult
                    .InvalidProtectedToken =>
                    AccountRegistrationDeliveryProcessingResult
                        .InvalidProtectedToken,

                _ => AccountRegistrationDeliveryProcessingResult
                    .InvalidMessage
            };

            return await RecordFailureAsync(
                claim, true, result, ct);
        }

        if (!await eligibility.IsEligibleAsync(claim, ct))
        {
            return await RecordFailureAsync(
                claim,
                true,
                AccountRegistrationDeliveryProcessingResult
                    .RegistrationIneligible,
                ct);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var leaseBudget = claim.LeaseExpiresAt - now -
            TimeSpan.FromSeconds(30);

        var registrationBudget = prepared.ExpiresAt.Value - now;

        var budget = leaseBudget < registrationBudget
            ? leaseBudget
            : registrationBudget;

        if (budget <= TimeSpan.Zero)
        {
            return await RecordFailureAsync(
                claim,
                false,
                AccountRegistrationDeliveryProcessingResult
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
                AccountRegistrationDeliveryProcessingResult
                    .DeliveryFailed,
                ct);
        }
        catch (OperationCanceledException)
        {
            return await RecordFailureAsync(
                claim,
                false,
                AccountRegistrationDeliveryProcessingResult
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
                "Registration delivery completed without an owned lease.");
        }

        return delivered
            ? AccountRegistrationDeliveryProcessingResult.Delivered
            : AccountRegistrationDeliveryProcessingResult.LeaseLost;
    }

    private async Task<AccountRegistrationDeliveryProcessingResult>
        RecordFailureAsync(
            AccountRegistrationDeliveryClaim claim,
            bool permanent,
            AccountRegistrationDeliveryProcessingResult result,
            CancellationToken ct)
    {
        logger.LogWarning(
            "Registration verification delivery could not be completed.");

        var updated = await failures.FailAsync(
            claim.DeliveryId,
            claim.LeaseId,
            permanent,
            ct);

        return updated
            ? result
            : AccountRegistrationDeliveryProcessingResult.LeaseLost;
    }
}
