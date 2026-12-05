using Npgsql;

namespace NexaFlow.API.Services.Account;

internal static class AccountRegistrationDatabaseExceptionClassifier
{
    internal static bool IsAccountUniquenessConflict(
        Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is PostgresException postgres)
            {
                return postgres.SqlState ==
                    PostgresErrorCodes.UniqueViolation &&
                    postgres.TableName == "AspNetUsers" &&
                    postgres.ConstraintName is
                        "EmailIndex" or "UserNameIndex";
            }
        }

        return false;
    }

    internal static bool IsReplacementConflict(
        Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is Microsoft.EntityFrameworkCore
                .DbUpdateConcurrencyException)
            {
                return true;
            }

            if (current is not PostgresException postgres)
            {
                continue;
            }

            if (postgres.SqlState is
                PostgresErrorCodes.SerializationFailure or
                PostgresErrorCodes.DeadlockDetected)
            {
                return true;
            }

            return postgres.SqlState ==
                PostgresErrorCodes.UniqueViolation &&
                postgres.TableName ==
                    "PendingAccountRegistrations" &&
                postgres.ConstraintName is
                    "UX_PendingAccountRegistrations_ActiveUser" or
                    "UX_PendingAccountRegistrations_ActiveEmail";
        }

        return false;
    }
}
