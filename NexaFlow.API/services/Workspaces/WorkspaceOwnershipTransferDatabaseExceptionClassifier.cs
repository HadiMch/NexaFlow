using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace NexaFlow.API.Services.Workspaces;

public static class WorkspaceOwnershipTransferDatabaseExceptionClassifier
{
    public static bool IsConflict(Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is DbUpdateConcurrencyException)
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

            if (postgres.SqlState ==
                PostgresErrorCodes.UniqueViolation &&
                postgres.ConstraintName is
                    "UX_WorkspaceOwnershipTransfers_PendingWorkspace" or
                    "UX_WorkspaceMemberships_SingleOwner")
            {
                return true;
            }
        }

        return false;
    }
}
