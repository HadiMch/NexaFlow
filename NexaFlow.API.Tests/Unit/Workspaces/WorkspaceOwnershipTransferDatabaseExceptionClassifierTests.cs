using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using Npgsql;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceOwnershipTransferDatabaseExceptionClassifierTests
{
    [Fact]
    public void EfConcurrencyException_IsConflict()
    {
        Assert.True(
            WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(new DbUpdateConcurrencyException()));
    }

    [Theory]
    [InlineData("40001", null, true)]
    [InlineData("40P01", null, true)]
    [InlineData("23505", "UX_WorkspaceOwnershipTransfers_PendingWorkspace", true)]
    [InlineData("23505", "UX_WorkspaceMemberships_SingleOwner", true)]
    [InlineData("23505", "UnrelatedConstraint", false)]
    [InlineData("23503", null, false)]
    [InlineData("23514", null, false)]
    [InlineData("08006", null, false)]
    public void PostgreSqlException_IsClassifiedCorrectly(
        string sqlState,
        string? constraint,
        bool expected)
    {
        var exception = new PostgresException(
            "Test database exception",
            "ERROR",
            "ERROR",
            sqlState,
            constraintName: constraint);

        Assert.Equal(expected,
            WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(exception));
    }

    [Fact]
    public void WrappedConcurrencyException_IsConflict()
    {
        var exception = new InvalidOperationException(
            "Wrapped",
            new DbUpdateConcurrencyException());

        Assert.True(
            WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(exception));
    }

    [Fact]
    public void UnrelatedException_IsNotConflict()
    {
        Assert.False(
            WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(new InvalidOperationException()));
    }
}
