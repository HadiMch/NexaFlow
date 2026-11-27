using Npgsql;

namespace NexaFlow.API.Services.Account;

internal static class EmailChangeReplacementExceptionClassifier
{
    internal static bool IsConflict(Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is not PostgresException postgres)
            {
                continue;
            }

            return postgres.SqlState is
                    PostgresErrorCodes.SerializationFailure or
                    PostgresErrorCodes.DeadlockDetected ||
                (
                    postgres.SqlState ==
                        PostgresErrorCodes.UniqueViolation &&
                    postgres.ConstraintName ==
                        "UX_PendingEmailChanges_ActiveUser"
                );
        }

        return false;
    }
}
