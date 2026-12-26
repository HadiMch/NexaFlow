namespace NexaFlow.API.Services.Mfa;

internal static class AccountMfaLockoutDuration
{
    public static int GetRemainingSeconds(
        DateTimeOffset? lockoutEnd,
        DateTimeOffset now)
    {
        if (!lockoutEnd.HasValue)
            return 900;

        return Math.Max(
            1,
            (int)Math.Ceiling(
                (lockoutEnd.Value - now).TotalSeconds));
    }
}
