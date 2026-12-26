using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AiConversationGenerationClaimConfiguration
    : IEntityTypeConfiguration<AiConversationGenerationClaim>
{
    public void Configure(
        EntityTypeBuilder<AiConversationGenerationClaim> builder)
    {
        builder.ToTable("AiConversationGenerationClaims", table =>
        {
            table.HasCheckConstraint(
                "CK_AiGenerationClaims_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_AiGenerationClaims_RequestId",
                "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'::uuid");

            table.HasCheckConstraint(
                "CK_AiGenerationClaims_LeaseId",
                "\"LeaseId\" <> '00000000-0000-0000-0000-000000000000'::uuid");
        });

        builder.HasKey(item => item.ConversationId);

        builder.HasIndex(item => item.ExpiresAt);

        builder.HasOne(item => item.Conversation)
            .WithOne()
            .HasForeignKey<AiConversationGenerationClaim>(
                item => item.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
