using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using Npgsql;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationDatabaseExceptionClassifierTests
{
    [Theory]
    [InlineData("EmailIndex")]
    [InlineData("UserNameIndex")]
    public void KnownAccountUniquenessViolation_IsRecognized(
        string constraint)
    {
        var exception = CreateException(
            PostgresErrorCodes.UniqueViolation,
            "AspNetUsers",
            constraint);

        Assert.True(
            AccountRegistrationDatabaseExceptionClassifier
                .IsAccountUniquenessConflict(exception));
    }

    [Fact]
    public void WrappedAccountUniquenessViolation_IsRecognized()
    {
        var exception = new DbUpdateException(
            "Synthetic persistence failure.",
            CreateException(
                PostgresErrorCodes.UniqueViolation,
                "AspNetUsers",
                "EmailIndex"));

        Assert.True(
            AccountRegistrationDatabaseExceptionClassifier
                .IsAccountUniquenessConflict(exception));
    }

    [Theory]
    [InlineData("23505", "AspNetUsers", "PK_AspNetUsers")]
    [InlineData("23505", "OtherTable", "EmailIndex")]
    [InlineData("23503", "AspNetUsers", "EmailIndex")]
    [InlineData("40001", "AspNetUsers", "EmailIndex")]
    [InlineData("40P01", "AspNetUsers", "EmailIndex")]
    [InlineData("23505", "PendingAccountRegistrations",
        "UX_PendingAccountRegistrations_ActiveEmail")]
    public void UnrelatedDatabaseFailure_IsNotSwallowed(
        string sqlState,
        string table,
        string constraint)
    {
        var exception = CreateException(
            sqlState, table, constraint);

        Assert.False(
            AccountRegistrationDatabaseExceptionClassifier
                .IsAccountUniquenessConflict(exception));
    }

    [Fact]
    public void UnrelatedException_IsNotRecognized()
    {
        Assert.False(
            AccountRegistrationDatabaseExceptionClassifier
                .IsAccountUniquenessConflict(
                    new InvalidOperationException()));
    }

    private static PostgresException CreateException(
        string sqlState,
        string table,
        string constraint)
    {
        return new PostgresException(
            "Synthetic database exception.",
            "ERROR",
            "ERROR",
            sqlState,
            tableName: table,
            constraintName: constraint);
    }
}
