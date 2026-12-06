using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeAuditPersistenceTests
{
    [Fact]
    public async Task AuditEntity_HasExpectedIndexes()
    {
        await using var fixture = new AuthenticationTestFixture();

        var entity = fixture.Db.Model
            .FindEntityType(typeof(WorkspacePurgeAuditEvent));

        Assert.NotNull(entity);

        Assert.Contains(entity.GetIndexes(), index =>
            index.Properties.Any(property =>
                property.Name == nameof(WorkspacePurgeAuditEvent.WorkspaceId)));

        Assert.Contains(entity.GetIndexes(), index =>
            index.Properties.Any(property =>
                property.Name == nameof(WorkspacePurgeAuditEvent.PurgedAt)));
    }

    [Fact]
    public async Task AuditEntity_HasNoWorkspaceForeignKey()
    {
        await using var fixture = new AuthenticationTestFixture();

        var entity = fixture.Db.Model
            .FindEntityType(typeof(WorkspacePurgeAuditEvent));

        Assert.NotNull(entity);

        Assert.DoesNotContain(
            entity.GetForeignKeys(),
            foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Workspace));
    }
}