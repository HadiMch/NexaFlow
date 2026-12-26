using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAiGenerationUsageAccounting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiGenerationUsages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Model = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    PromptTokens = table.Column<int>(type: "integer", nullable: true),
                    CompletionTokens = table.Column<int>(type: "integer", nullable: true),
                    BusinessContextRequested = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiGenerationUsages", x => x.Id);
                    table.CheckConstraint("CK_AiGenerationUsages_Completion", "(\"Status\" = 'Reserved' AND \"CompletedAt\" IS NULL) OR (\"Status\" <> 'Reserved' AND \"CompletedAt\" IS NOT NULL AND \"CompletedAt\" >= \"StartedAt\")");
                    table.CheckConstraint("CK_AiGenerationUsages_Status", "\"Status\" IN ('Reserved', 'Completed', 'Failed', 'Cancelled')");
                    table.CheckConstraint("CK_AiGenerationUsages_Tokens", "(\"PromptTokens\" IS NULL OR \"PromptTokens\" >= 0) AND (\"CompletionTokens\" IS NULL OR \"CompletionTokens\" >= 0)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiGenerationUsages_LeaseId",
                table: "AiGenerationUsages",
                column: "LeaseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiGenerationUsages_Status_StartedAt",
                table: "AiGenerationUsages",
                columns: new[] { "Status", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AiGenerationUsages_UserId_StartedAt",
                table: "AiGenerationUsages",
                columns: new[] { "UserId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AiGenerationUsages_WorkspaceId_StartedAt",
                table: "AiGenerationUsages",
                columns: new[] { "WorkspaceId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiGenerationUsages");
        }
    }
}
