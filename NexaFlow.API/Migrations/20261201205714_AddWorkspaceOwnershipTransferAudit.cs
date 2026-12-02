using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceOwnershipTransferAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkspaceOwnershipTransferAuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransferId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkspaceOwnershipTransferAuditEvents", x => x.Id);
                    table.CheckConstraint("CK_OwnershipAudit_Actor", "length(btrim(\"ActorUserId\")) > 0");
                    table.CheckConstraint("CK_OwnershipAudit_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000' AND\n\"WorkspaceId\" <> '00000000-0000-0000-0000-000000000000' AND\n\"TransferId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_OwnershipAudit_Session", "(\"Type\" = 5 AND \"SessionId\" IS NULL) OR\n(\"Type\" <> 5 AND \"SessionId\" IS NOT NULL AND\n\"SessionId\" <> '00000000-0000-0000-0000-000000000000')");
                    table.CheckConstraint("CK_OwnershipAudit_Type", "\"Type\" IN (1, 2, 3, 4, 5)");
                    table.ForeignKey(
                        name: "FK_WorkspaceOwnershipTransferAuditEvents_Workspaces_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "Workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceOwnershipTransferAuditEvents_TransferId_Type",
                table: "WorkspaceOwnershipTransferAuditEvents",
                columns: new[] { "TransferId", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceOwnershipTransferAuditEvents_WorkspaceId_OccurredA~",
                table: "WorkspaceOwnershipTransferAuditEvents",
                columns: new[] { "WorkspaceId", "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_OwnershipAudit_TerminalEvent",
                table: "WorkspaceOwnershipTransferAuditEvents",
                column: "TransferId",
                unique: true,
                filter: "\"Type\" IN (2, 3, 4, 5)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkspaceOwnershipTransferAuditEvents");
        }
    }
}
