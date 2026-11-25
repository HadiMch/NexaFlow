using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class PendingEmailChangeConfiguration
    : IEntityTypeConfiguration<PendingEmailChange>
{
    public void Configure(
        EntityTypeBuilder<PendingEmailChange> entity)
    {
        entity.ToTable("PendingEmailChanges");

        entity.HasKey(request => request.Id);

        entity.HasOne(request => request.User)
            .WithMany()
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.Property(request => request.CreatedAt)
            .IsRequired();

        entity.Property(request => request.ExpiresAt)
            .IsRequired();

        entity.Property(request => request.ConcurrencyStamp)
            .IsConcurrencyToken();

        entity.HasIndex(request => request.UserId);

        entity.HasIndex(request => request.ExpiresAt);

        entity.HasIndex(request => request.UserId)
            .HasDatabaseName("UX_PendingEmailChanges_ActiveUser")
            .IsUnique()
            .HasFilter(
                "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");
    }
}