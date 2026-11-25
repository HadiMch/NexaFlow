using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using Npgsql;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class EmailChangeDatabaseExceptionClassifierTests
{
    [Theory]
    [InlineData(PostgresErrorCodes.SerializationFailure)]
    [InlineData(PostgresErrorCodes.DeadlockDetected)]
    public void DirectConcurrencyException_IsRecognized(
        string sqlState)
    {
        var exception = CreatePostgresException(sqlState);

        Assert.True(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));
    }

    [Theory]
    [InlineData(PostgresErrorCodes.SerializationFailure)]
    [InlineData(PostgresErrorCodes.DeadlockDetected)]
    public void WrappedConcurrencyException_IsRecognized(
        string sqlState)
    {
        var exception = new InvalidOperationException(
            "Database execution failed.",
            CreatePostgresException(sqlState));

        Assert.True(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));
    }

    [Theory]
    [InlineData(PostgresErrorCodes.SerializationFailure)]
    [InlineData(PostgresErrorCodes.DeadlockDetected)]
    public void DeeplyWrappedConcurrencyException_IsRecognized(
        string sqlState)
    {
        var exception = new InvalidOperationException(
            "Database execution failed.",
            new DbUpdateException(
                "Database update failed.",
                CreatePostgresException(sqlState)));

        Assert.True(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));
    }

    [Theory]
    [InlineData("EmailIndex")]
    [InlineData("UserNameIndex")]
    public void IdentityUniquenessConflict_IsRecognized(
        string constraintName)
    {
        var exception = CreatePostgresException(
            PostgresErrorCodes.UniqueViolation,
            "AspNetUsers",
            constraintName);

        Assert.True(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));
    }

    [Theory]
    [InlineData("EmailIndex")]
    [InlineData("UserNameIndex")]
    public void WrappedIdentityUniquenessConflict_IsRecognized(
        string constraintName)
    {
        var exception = new InvalidOperationException(
            "Database execution failed.",
            new DbUpdateException(
                "Database update failed.",
                CreatePostgresException(
                    PostgresErrorCodes.UniqueViolation,
                    "AspNetUsers",
                    constraintName)));

        Assert.True(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));
    }

    [Theory]
    [InlineData("AspNetUsers", "UnexpectedIndex")]
    [InlineData("AspNetUsers", null)]
    [InlineData("OtherTable", "EmailIndex")]
    [InlineData("OtherTable", "UserNameIndex")]
    [InlineData(
        "PendingEmailChanges",
        "UX_PendingEmailChanges_ActiveUser")]
    public void UnrelatedUniquenessConflict_IsNotRecognized(
        string tableName,
        string? constraintName)
    {
        var exception = CreatePostgresException(
            PostgresErrorCodes.UniqueViolation,
            tableName,
            constraintName);

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));
    }

    [Theory]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation)]
    [InlineData(PostgresErrorCodes.NotNullViolation)]
    [InlineData(PostgresErrorCodes.CheckViolation)]
    [InlineData(PostgresErrorCodes.QueryCanceled)]
    public void UnrelatedPostgresError_IsNotRecognized(
        string sqlState)
    {
        var exception = new DbUpdateException(
            "Database update failed.",
            CreatePostgresException(
                sqlState,
                "AspNetUsers",
                "EmailIndex"));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));
    }

    [Fact]
    public void OrdinaryInvalidOperationException_IsNotRecognized()
    {
        var exception = new InvalidOperationException(
            "An unrelated application failure occurred.");

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));
    }

    [Fact]
    public void CancellationException_IsNotRecognized()
    {
        var exception = new OperationCanceledException();

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));
    }

    [Fact]
    public void ExceptionMessageAlone_DoesNotDetermineClassification()
    {
        var exception = new InvalidOperationException(
            "40001 40P01 23505 EmailIndex UserNameIndex");

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception));

        Assert.False(
            EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception));
    }

    private static PostgresException CreatePostgresException(
        string sqlState,
        string? tableName = null,
        string? constraintName = null)
    {
        return new PostgresException(
            messageText: "Simulated PostgreSQL failure.",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: sqlState,
            tableName: tableName,
            constraintName: constraintName);
    }
}