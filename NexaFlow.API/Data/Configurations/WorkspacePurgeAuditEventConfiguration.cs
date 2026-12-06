using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class WorkspacePurgeAuditEventConfiguration
    : IEntityTypeConfiguration<WorkspacePurgeAuditEvent>
{
    public void Configure(
        EntityTypeBuilder<WorkspacePurgeAuditEvent> builder)
    {
        builder.HasKey(item => item.Id);

        builder.Property(item => item.WorkspaceName)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(item => item.PurgedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(item => item.DeletionRequestedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(item => item.Reason)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(item => item.WorkspaceId);

        builder.HasIndex(item => item.PurgedAt);
    }
}
