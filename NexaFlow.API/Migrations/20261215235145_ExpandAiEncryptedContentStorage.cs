using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class ExpandAiEncryptedContentStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AiConversationMessages_Content",
                table: "AiConversationMessages");

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "AiConversationMessages",
                type: "character varying(524288)",
                maxLength: 524288,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(65536)",
                oldMaxLength: 65536);

            migrationBuilder.AddCheckConstraint(
                name: "CK_AiConversationMessages_Content",
                table: "AiConversationMessages",
                sql: "char_length(btrim(\"Content\")) BETWEEN 1 AND 524288");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AiConversationMessages_Content",
                table: "AiConversationMessages");

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "AiConversationMessages",
                type: "character varying(65536)",
                maxLength: 65536,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(524288)",
                oldMaxLength: 524288);

            migrationBuilder.AddCheckConstraint(
                name: "CK_AiConversationMessages_Content",
                table: "AiConversationMessages",
                sql: "char_length(btrim(\"Content\")) BETWEEN 1 AND 65536");
        }
    }
}
