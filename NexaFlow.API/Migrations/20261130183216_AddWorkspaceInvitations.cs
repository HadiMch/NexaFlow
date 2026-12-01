using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkspaceInvitations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvitedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    RecipientEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    NormalizedRecipientEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeclinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AcceptedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkspaceInvitations", x => x.Id);
                    table.CheckConstraint("CK_WorkspaceInvitations_AcceptanceIdentity", "(\"AcceptedAt\" IS NULL AND \"AcceptedByUserId\" IS NULL)\nOR\n(\"AcceptedAt\" IS NOT NULL AND\n \"AcceptedByUserId\" IS NOT NULL AND\n length(btrim(\"AcceptedByUserId\")) > 0)");
                    table.CheckConstraint("CK_WorkspaceInvitations_AcceptedAt", "\"AcceptedAt\" IS NULL OR\n(\n    \"AcceptedAt\" >= \"CreatedAt\" AND\n    \"AcceptedAt\" < \"ExpiresAt\"\n)");
                    table.CheckConstraint("CK_WorkspaceInvitations_DeclinedAt", "\"DeclinedAt\" IS NULL OR\n(\n    \"DeclinedAt\" >= \"CreatedAt\" AND\n    \"DeclinedAt\" < \"ExpiresAt\"\n)");
                    table.CheckConstraint("CK_WorkspaceInvitations_Expiration", "\"ExpiresAt\" > \"CreatedAt\"");
                    table.CheckConstraint("CK_WorkspaceInvitations_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000' AND\n\"WorkspaceId\" <> '00000000-0000-0000-0000-000000000000' AND\n\"ConcurrencyStamp\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_WorkspaceInvitations_RequiredValues", "length(btrim(\"InvitedByUserId\")) > 0 AND\nlength(btrim(\"RecipientEmail\")) > 0 AND\nlength(btrim(\"NormalizedRecipientEmail\")) > 0");
                    table.CheckConstraint("CK_WorkspaceInvitations_RevokedAt", "\"RevokedAt\" IS NULL OR\n\"RevokedAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_WorkspaceInvitations_TerminalState", "num_nonnulls(\n    \"AcceptedAt\",\n    \"DeclinedAt\",\n    \"RevokedAt\"\n) <= 1");
                    table.CheckConstraint("CK_WorkspaceInvitations_TokenHash", "\"TokenHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_WorkspaceInvitations_Workspaces_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "Workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitations_AcceptedByUserId",
                table: "WorkspaceInvitations",
                column: "AcceptedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitations_ExpiresAt",
                table: "WorkspaceInvitations",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitations_InvitedByUserId",
                table: "WorkspaceInvitations",
                column: "InvitedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitations_TokenHash",
                table: "WorkspaceInvitations",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_WorkspaceInvitations_PendingRecipient",
                table: "WorkspaceInvitations",
                columns: new[] { "WorkspaceId", "NormalizedRecipientEmail" },
                unique: true,
                filter: "\"AcceptedAt\" IS NULL AND\n\"DeclinedAt\" IS NULL AND\n\"RevokedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkspaceInvitations");
        }
    }
}
