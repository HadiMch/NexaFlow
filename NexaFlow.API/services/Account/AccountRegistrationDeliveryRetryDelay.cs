using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public static class AccountRegistrationDeliveryRetryDelay
{
    public static TimeSpan Calculate(
        int attemptCount,
        AccountRegistrationDeliveryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (attemptCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(attemptCount));
        }

        if (options.InitialRetryDelaySeconds < 1 ||
            options.MaxRetryDelaySeconds <
                options.InitialRetryDelaySeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options));
        }

        long delay = options.InitialRetryDelaySeconds;

        var maximum = options.MaxRetryDelaySeconds;

        for (var attempt = 1;
            attempt < attemptCount && delay < maximum;
            attempt++)
        {
            delay = Math.Min(delay * 2, maximum);
        }

        return TimeSpan.FromSeconds(delay);
    }
}
