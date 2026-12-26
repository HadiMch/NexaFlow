using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountSessionConfiguration
    : IEntityTypeConfiguration<AccountSession>
{
    public void Configure(
        EntityTypeBuilder<AccountSession> builder)
    {
        builder.ToTable("AccountSessions", table =>
        {
            table.HasCheckConstraint(
                "CK_AccountSessions_Identifier",
                "\"Id\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_AccountSessions_RevocationReason",
                "\"RevocationReason\" IS NULL OR length(btrim(\"RevocationReason\")) > 0");

            table.HasCheckConstraint(
                "CK_AccountSessions_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_AccountSessions_LastSeen",
                "\"LastSeenAt\" >= \"CreatedAt\" AND \"LastSeenAt\" < \"ExpiresAt\"");

            table.HasCheckConstraint(
                "CK_AccountSessions_Revocation",
                "(\"RevokedAt\" IS NULL AND \"RevocationReason\" IS NULL) OR " +
                "(\"RevokedAt\" IS NOT NULL AND \"RevocationReason\" IS NOT NULL " +
                "AND \"RevokedAt\" >= \"CreatedAt\")");
        });

        builder.HasKey(session => session.Id);

        builder.Property(session => session.IsPersistent)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(session => session.Id)
            .ValueGeneratedNever();

        builder.Property(session => session.UserId)
            .IsRequired();

        builder.Property(session => session.RevocationReason)
            .HasMaxLength(64);

        builder.Property(session => session.UserAgent)
            .HasMaxLength(512);

        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(session => new
        {
            session.UserId,
            session.RevokedAt,
            session.ExpiresAt
        });

        builder.HasIndex(session => session.ExpiresAt);
    }
}
