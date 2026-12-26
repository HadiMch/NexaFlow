using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountMfaChallengeConfiguration
    : IEntityTypeConfiguration<AccountMfaChallenge>
{
    public void Configure(
        EntityTypeBuilder<AccountMfaChallenge> builder)
    {
        builder.ToTable("AccountMfaChallenges", table =>
        {
            table.HasCheckConstraint(
                "CK_MfaChallenge_Identifier",
                "\"Id\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_MfaChallenge_TokenHash",
                "\"TokenHash\" ~ '^[0-9A-F]{64}$'");

            table.HasCheckConstraint(
                "CK_MfaChallenge_Stamp",
                "length(btrim(\"SecurityStamp\")) > 0");

            table.HasCheckConstraint(
                "CK_MfaChallenge_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_MfaChallenge_Attempts",
                "\"FailedAttempts\" BETWEEN 0 AND 5");

            table.HasCheckConstraint(
                "CK_MfaChallenge_Consumption",
                "\"ConsumedAt\" IS NULL OR " +
                "(\"ConsumedAt\" >= \"CreatedAt\" AND " +
                "\"ConsumedAt\" < \"ExpiresAt\" AND " +
                "\"FailedAttempts\" < 5)");

            table.HasCheckConstraint(
                "CK_MfaChallenge_Cancellation",
                "\"CancelledAt\" IS NULL OR " +
                "\"CancelledAt\" >= \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_MfaChallenge_TerminalState",
                "\"ConsumedAt\" IS NULL OR \"CancelledAt\" IS NULL");
        });

        builder.HasKey(item => item.Id);

        builder.Property(challenge => challenge.RememberMe)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.UserId)
            .IsRequired();

        builder.Property(item => item.TokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(item => item.SecurityStamp)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => item.TokenHash)
            .IsUnique();

        builder.HasIndex(item => new
        {
            item.UserId,
            item.ConsumedAt,
            item.CancelledAt,
            item.ExpiresAt
        });

        builder.HasIndex(item => item.ExpiresAt);
    }
}
