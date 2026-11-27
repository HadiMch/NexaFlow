using Npgsql;

namespace NexaFlow.API.Services.Account;

internal static class PasswordResetDatabaseExceptionClassifier
{
    internal static bool IsReplacementConflict(
        Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is PostgresException postgres)
            {
                return IsPostgresConflict(postgres);
            }
        }

        return false;
    }

    internal static bool IsConcurrencyConflict(
        Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is PostgresException postgres)
            {
                return postgres.SqlState is
                    PostgresErrorCodes.SerializationFailure or
                    PostgresErrorCodes.DeadlockDetected;
            }
        }

        return false;
    }

    private static bool IsPostgresConflict(
        PostgresException exception)
    {
        return exception.SqlState ==
                PostgresErrorCodes.SerializationFailure ||
            exception.SqlState ==
                PostgresErrorCodes.DeadlockDetected ||
            (
                exception.SqlState ==
                    PostgresErrorCodes.UniqueViolation &&
                exception.ConstraintName ==
                    "UX_PendingPasswordResets_ActiveUser"
            );
    }
}
