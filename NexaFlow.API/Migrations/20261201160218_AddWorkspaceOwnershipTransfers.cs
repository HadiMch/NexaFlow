using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceOwnershipTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkspaceOwnershipTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    RecipientUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeclinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkspaceOwnershipTransfers", x => x.Id);
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_AcceptedAt", "\"AcceptedAt\" IS NULL OR\n(\n    \"AcceptedAt\" >= \"CreatedAt\" AND\n    \"AcceptedAt\" < \"ExpiresAt\"\n)");
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_CancelledAt", "\"CancelledAt\" IS NULL OR\n\"CancelledAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_DeclinedAt", "\"DeclinedAt\" IS NULL OR\n(\n    \"DeclinedAt\" >= \"CreatedAt\" AND\n    \"DeclinedAt\" < \"ExpiresAt\"\n)");
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_Expiration", "\"ExpiresAt\" > \"CreatedAt\"");
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000' AND\n\"WorkspaceId\" <> '00000000-0000-0000-0000-000000000000' AND\n\"ConcurrencyStamp\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_Participants", "length(btrim(\"RequestedByUserId\")) > 0 AND\nlength(btrim(\"RecipientUserId\")) > 0 AND\n\"RequestedByUserId\" <> \"RecipientUserId\"");
                    table.CheckConstraint("CK_WorkspaceOwnershipTransfers_TerminalState", "num_nonnulls(\n    \"AcceptedAt\",\n    \"DeclinedAt\",\n    \"CancelledAt\"\n) <= 1");
                    table.ForeignKey(
                        name: "FK_WorkspaceOwnershipTransfers_Workspaces_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "Workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceOwnershipTransfers_ExpiresAt",
                table: "WorkspaceOwnershipTransfers",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceOwnershipTransfers_RecipientUserId",
                table: "WorkspaceOwnershipTransfers",
                column: "RecipientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceOwnershipTransfers_RequestedByUserId",
                table: "WorkspaceOwnershipTransfers",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_WorkspaceOwnershipTransfers_PendingWorkspace",
                table: "WorkspaceOwnershipTransfers",
                column: "WorkspaceId",
                unique: true,
                filter: "\"AcceptedAt\" IS NULL AND\n\"DeclinedAt\" IS NULL AND\n\"CancelledAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkspaceOwnershipTransfers");
        }
    }
}
