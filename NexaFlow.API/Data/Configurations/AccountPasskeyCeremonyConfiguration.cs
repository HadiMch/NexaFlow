using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountPasskeyCeremonyConfiguration
    : IEntityTypeConfiguration<AccountPasskeyCeremony>
{
    public void Configure(EntityTypeBuilder<AccountPasskeyCeremony> builder)
    {
        builder.ToTable("AccountPasskeyCeremonies");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RememberMe)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasMaxLength(450);

        builder.Property(x => x.OptionsJson)
            .IsRequired();

        builder.Property(x => x.ChallengeHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.SecurityStamp)
            .HasMaxLength(256);

        builder.HasIndex(x => new
        {
            x.Purpose,
            x.ExpiresAt,
            x.ConsumedAt
        });

        builder.HasIndex(x => new
        {
            x.UserId,
            x.Purpose,
            x.CreatedAt
        });
    }
}
