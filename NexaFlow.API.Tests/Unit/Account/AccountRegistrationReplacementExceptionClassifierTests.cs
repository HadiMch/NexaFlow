using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using Npgsql;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationReplacementExceptionClassifierTests
{
    [Theory]
    [InlineData("23505", "PendingAccountRegistrations",
        "UX_PendingAccountRegistrations_ActiveUser")]
    [InlineData("23505", "PendingAccountRegistrations",
        "UX_PendingAccountRegistrations_ActiveEmail")]
    [InlineData("40001", null, null)]
    [InlineData("40P01", null, null)]
    public void KnownReplacementConflict_IsRecognized(
        string sqlState,
        string? table,
        string? constraint)
    {
        var exception = new PostgresException(
            "Synthetic database failure.",
            "ERROR",
            "ERROR",
            sqlState,
            tableName: table,
            constraintName: constraint);

        Assert.True(
            AccountRegistrationDatabaseExceptionClassifier
                .IsReplacementConflict(exception));
    }

    [Theory]
    [InlineData("23505", "AspNetUsers", "EmailIndex")]
    [InlineData("23505", "OtherTable",
        "UX_PendingAccountRegistrations_ActiveUser")]
    [InlineData("23503", "PendingAccountRegistrations",
        "UX_PendingAccountRegistrations_ActiveUser")]
    public void UnrelatedFailure_IsNotRecognized(
        string sqlState,
        string table,
        string constraint)
    {
        var exception = new PostgresException(
            "Synthetic database failure.",
            "ERROR",
            "ERROR",
            sqlState,
            tableName: table,
            constraintName: constraint);

        Assert.False(
            AccountRegistrationDatabaseExceptionClassifier
                .IsReplacementConflict(exception));
    }

    [Fact]
    public void EntityConcurrencyConflict_IsRecognized()
    {
        Assert.True(
            AccountRegistrationDatabaseExceptionClassifier
                .IsReplacementConflict(
                    new DbUpdateConcurrencyException()));
    }
}
