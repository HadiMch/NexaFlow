using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class ExternalAuthenticationOperationConfiguration
    : IEntityTypeConfiguration<ExternalAuthenticationOperation>
{
    public void Configure(
        EntityTypeBuilder<ExternalAuthenticationOperation> builder)
    {
        builder.ToTable("ExternalAuthenticationOperations", table =>
        {
            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_Identifier",
                "\"Id\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_Provider",
                "\"Provider\" IN ('Google', 'Microsoft')");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_Purpose",
                "\"Purpose\" IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\" AND " +
                "\"ExpiresAt\" <= \"CreatedAt\" + INTERVAL '5 minutes'");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_Consumption",
                "\"ConsumedAt\" IS NULL OR " +
                "(\"ConsumedAt\" >= \"CreatedAt\" AND " +
                "\"ConsumedAt\" < \"ExpiresAt\")");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_StateHash",
                "\"StateHash\" ~ '^[A-F0-9]{64}$'");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_BrowserHash",
                "\"BrowserBindingHash\" ~ '^[A-F0-9]{64}$'");

            table.HasCheckConstraint(
                "CK_ExternalAuthOperations_Context",
                "(\"Purpose\" = 3 AND " +
                "\"UserId\" IS NOT NULL AND LENGTH(\"UserId\") > 0 AND " +
                "\"SessionId\" IS NOT NULL AND " +
                "\"SessionId\" <> '00000000-0000-0000-0000-000000000000' AND " +
                "\"SecurityStamp\" IS NOT NULL AND " +
                "LENGTH(\"SecurityStamp\") > 0 AND NOT \"RememberMe\") OR " +
                "(\"Purpose\" IN (1, 2) AND " +
                "\"UserId\" IS NULL AND \"SessionId\" IS NULL AND " +
                "\"SecurityStamp\" IS NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Provider)
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(x => x.Purpose)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.StateHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.BrowserBindingHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasMaxLength(450);

        builder.Property(x => x.SecurityStamp)
            .HasMaxLength(256);

        builder.Property(x => x.RememberMe)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.ReturnPath)
            .HasMaxLength(2048)
            .IsRequired();

        builder.HasIndex(x => x.StateHash)
            .IsUnique();

        builder.HasIndex(x => x.ExpiresAt);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.Purpose,
            x.ExpiresAt
        });
    }
}
