namespace NexaFlow.API.Services.AI;

internal static class AiGenerationQuotaPolicy
{
    internal static bool CanReserve(
        int accountUsage,
        int workspaceUsage,
        int accountLimit,
        int workspaceLimit)
    {
        return accountUsage >= 0 &&
            workspaceUsage >= 0 &&
            accountLimit > 0 &&
            workspaceLimit > 0 &&
            accountUsage < accountLimit &&
            workspaceUsage < workspaceLimit;
    }

    internal static DateTime GetDayStart(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "A UTC timestamp is required.",
                nameof(utcNow));
        }

        return utcNow.Date;
    }
}
