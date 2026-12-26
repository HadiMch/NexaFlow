using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountSecurityEventConfiguration
    : IEntityTypeConfiguration<AccountSecurityEvent>
{
    public void Configure(
        EntityTypeBuilder<AccountSecurityEvent> builder)
    {
        builder.ToTable("AccountSecurityEvents", table =>
        {
            table.HasCheckConstraint(
                "CK_AccountSecurityEvents_Identifier",
                "\"Id\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_AccountSecurityEvents_Type",
                "\"Type\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20)");

            table.HasCheckConstraint(
                "CK_AccountSecurityEvents_SessionIdentifier",
                "\"SessionId\" IS NULL OR " +
                "\"SessionId\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_AccountSecurityEvents_AffectedSessionCount",
                "(\"Type\" = 5 AND \"AffectedSessionCount\" IS NOT NULL " +
                "AND \"AffectedSessionCount\" >= 0) OR " +
                "(\"Type\" <> 5 AND \"AffectedSessionCount\" IS NULL)");

            table.HasCheckConstraint(
                "CK_AccountSecurityEvents_LockoutEnd",
                "(\"Type\" = 9 AND \"LockoutEnd\" IS NOT NULL) OR " +
                "(\"Type\" <> 9 AND \"LockoutEnd\" IS NULL)");
        });

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.UserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(item => item.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(item => item.OccurredAt)
            .IsRequired();

        builder.Property(item => item.LockoutEnd);

        builder.Property(item => item.UserAgent)
            .HasMaxLength(512);

        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => new
        {
            item.UserId,
            item.OccurredAt,
            item.Id
        });

        builder.HasIndex(item => item.OccurredAt);

        builder.HasIndex(item => new
        {
            item.UserId,
            item.LockoutEnd
        })
        .IsUnique()
        .HasFilter(
            "\"Type\" = 9 AND \"LockoutEnd\" IS NOT NULL");
    }
}
