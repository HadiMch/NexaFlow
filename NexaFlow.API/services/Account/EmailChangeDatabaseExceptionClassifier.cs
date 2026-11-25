using Npgsql;

namespace NexaFlow.API.Services.Account;

internal static class EmailChangeDatabaseExceptionClassifier
{
    internal static bool IsEmailUniquenessConflict(
        Exception exception)
    {
        var postgresException =
            FindPostgresException(exception);

        return postgresException is not null &&
            postgresException.SqlState ==
                PostgresErrorCodes.UniqueViolation &&
            postgresException.TableName ==
                "AspNetUsers" &&
            postgresException.ConstraintName is
                "EmailIndex" or "UserNameIndex";
    }

    internal static bool IsConcurrencyConflict(
        Exception exception)
    {
        var postgresException =
            FindPostgresException(exception);

        return postgresException is not null &&
            postgresException.SqlState is
                PostgresErrorCodes.SerializationFailure or
                PostgresErrorCodes.DeadlockDetected;
    }

    private static PostgresException? FindPostgresException(
        Exception exception)
    {
        Exception? current = exception;

        while (current is not null)
        {
            if (current is PostgresException postgresException)
            {
                return postgresException;
            }

            current = current.InnerException;
        }

        return null;
    }
}