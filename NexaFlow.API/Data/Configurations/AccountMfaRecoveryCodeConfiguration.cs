using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountMfaRecoveryCodeConfiguration
    : IEntityTypeConfiguration<AccountMfaRecoveryCode>
{
    public void Configure(
        EntityTypeBuilder<AccountMfaRecoveryCode> builder)
    {
        builder.ToTable("AccountMfaRecoveryCodes", table =>
        {
            table.HasCheckConstraint(
                "CK_MfaRecoveryCode_Identifier",
                "\"Id\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_MfaRecoveryCode_Hash",
                "\"CodeHash\" ~ '^[0-9A-F]{64}$'");

            table.HasCheckConstraint(
                "CK_MfaRecoveryCode_Consumption",
                "\"ConsumedAt\" IS NULL OR " +
                "\"ConsumedAt\" >= \"CreatedAt\"");
        });

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.UserId)
            .IsRequired();

        builder.Property(item => item.CodeHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => new
        {
            item.UserId,
            item.CodeHash
        })
        .IsUnique();

        builder.HasIndex(item => new
        {
            item.UserId,
            item.ConsumedAt
        });
    }
}
