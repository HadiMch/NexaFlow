using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAiConversationRequestDeduplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RequestId",
                table: "AiConversationMessages",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiConversationMessages_ConversationId_RequestId_Role",
                table: "AiConversationMessages",
                columns: new[] { "ConversationId", "RequestId", "Role" },
                unique: true,
                filter: "\"RequestId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AiConversationMessages_ConversationId_RequestId_Role",
                table: "AiConversationMessages");

            migrationBuilder.DropColumn(
                name: "RequestId",
                table: "AiConversationMessages");
        }
    }
}
