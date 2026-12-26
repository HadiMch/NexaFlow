using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspacePurgeAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkspacePurgeAuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    PurgedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    DeletionRequestedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    DeletionRequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PurgeEligibleAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PurgedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkspacePurgeAuditEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspacePurgeAuditEvents_PurgedAt",
                table: "WorkspacePurgeAuditEvents",
                column: "PurgedAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspacePurgeAuditEvents_WorkspaceId",
                table: "WorkspacePurgeAuditEvents",
                column: "WorkspaceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkspacePurgeAuditEvents");
        }
    }
}
