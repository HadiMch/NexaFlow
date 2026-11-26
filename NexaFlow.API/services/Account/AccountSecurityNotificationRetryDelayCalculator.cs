using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationRetryDelayCalculator(
    IOptions<AccountSecurityNotificationOptions> options)
{
    public TimeSpan Calculate(int attemptCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(
            attemptCount, 1);

        var settings = options.Value;

        long delay = settings.InitialRetryDelaySeconds;
        long maximum = settings.MaxRetryDelaySeconds;

        for (var attempt = 1;
             attempt < attemptCount && delay < maximum;
             attempt++)
        {
            delay = Math.Min(delay * 2, maximum);
        }

        return TimeSpan.FromSeconds(
            Math.Min(delay, maximum));
    }
}
