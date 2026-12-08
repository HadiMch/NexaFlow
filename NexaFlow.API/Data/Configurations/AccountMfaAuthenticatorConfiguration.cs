using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountMfaAuthenticatorConfiguration
    : IEntityTypeConfiguration<AccountMfaAuthenticator>
{
    public void Configure(
        EntityTypeBuilder<AccountMfaAuthenticator> builder)
    {
        builder.ToTable("AccountMfaAuthenticators", table =>
        {
            table.HasCheckConstraint(
                "CK_MfaAuthenticator_Key",
                "length(btrim(\"ProtectedKey\")) > 0");

            table.HasCheckConstraint(
                "CK_MfaAuthenticator_Stamp",
                "length(btrim(\"EnrollmentSecurityStamp\")) > 0");

            table.HasCheckConstraint(
                "CK_MfaAuthenticator_Session",
                "\"EnrollmentSessionId\" <> '00000000-0000-0000-0000-000000000000'");

            table.HasCheckConstraint(
                "CK_MfaAuthenticator_Expiration",
                "\"EnrollmentExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_MfaAuthenticator_Enabled",
                "\"EnabledAt\" IS NULL OR " +
                "(\"EnabledAt\" >= \"CreatedAt\" AND " +
                "\"EnabledAt\" < \"EnrollmentExpiresAt\")");

            table.HasCheckConstraint(
                "CK_MfaAuthenticator_TimeStep",
                "\"LastAcceptedTimeStep\" IS NULL OR " +
                "\"LastAcceptedTimeStep\" >= 0");

            table.HasCheckConstraint(
                "CK_MfaAuthenticator_State",
                "(\"EnabledAt\" IS NULL AND \"LastAcceptedTimeStep\" IS NULL) OR " +
                "(\"EnabledAt\" IS NOT NULL AND \"LastAcceptedTimeStep\" IS NOT NULL)");
        });

        builder.HasKey(item => item.UserId);

        builder.Property(item => item.UserId)
            .ValueGeneratedNever();

        builder.Property(item => item.ProtectedKey)
            .IsRequired()
            .HasMaxLength(2048);

        builder.Property(item => item.EnrollmentSecurityStamp)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(
                item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
