using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceInvitationDeliveries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkspaceInvitationDeliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InvitationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProtectedToken = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    LeaseExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkspaceInvitationDeliveries", x => x.Id);
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_Attempts", "\"AttemptCount\" >= 0");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_CancelledAt", "(\n    \"Status\" = 'Cancelled' AND\n    \"CancelledAt\" IS NOT NULL AND\n    \"CancelledAt\" >= \"CreatedAt\"\n)\nOR\n(\n    \"Status\" <> 'Cancelled' AND\n    \"CancelledAt\" IS NULL\n)");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_DeliveredAt", "(\n    \"Status\" = 'Delivered' AND\n    \"DeliveredAt\" IS NOT NULL AND\n    \"LastAttemptAt\" IS NOT NULL AND\n    \"DeliveredAt\" >= \"LastAttemptAt\"\n)\nOR\n(\n    \"Status\" <> 'Delivered' AND\n    \"DeliveredAt\" IS NULL\n)");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_FailedAt", "(\n    \"Status\" = 'Failed' AND\n    \"FailedAt\" IS NOT NULL AND\n    \"FailedAt\" >= \"CreatedAt\"\n)\nOR\n(\n    \"Status\" <> 'Failed' AND\n    \"FailedAt\" IS NULL\n)");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000' AND\n\"InvitationId\" <> '00000000-0000-0000-0000-000000000000' AND\n\"ConcurrencyStamp\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_LastAttempt", "(\n    \"AttemptCount\" = 0 AND\n    \"LastAttemptAt\" IS NULL\n)\nOR\n(\n    \"AttemptCount\" > 0 AND\n    \"LastAttemptAt\" IS NOT NULL AND\n    \"LastAttemptAt\" >= \"CreatedAt\"\n)");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_Lease", "(\n    \"Status\" = 'Processing' AND\n    \"LeaseId\" IS NOT NULL AND\n    \"LeaseId\" <> '00000000-0000-0000-0000-000000000000' AND\n    \"LeaseExpiresAt\" IS NOT NULL AND\n    \"LastAttemptAt\" IS NOT NULL AND\n    \"LeaseExpiresAt\" > \"LastAttemptAt\"\n)\nOR\n(\n    \"Status\" <> 'Processing' AND\n    \"LeaseId\" IS NULL AND\n    \"LeaseExpiresAt\" IS NULL\n)");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_NextAttempt", "\"NextAttemptAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_ProtectedToken", "(\n    \"Status\" IN ('Pending', 'Processing') AND\n    \"ProtectedToken\" IS NOT NULL AND\n    length(btrim(\"ProtectedToken\")) > 0\n)\nOR\n(\n    \"Status\" IN ('Delivered', 'Failed', 'Cancelled') AND\n    \"ProtectedToken\" IS NULL\n)");
                    table.CheckConstraint("CK_WorkspaceInvitationDeliveries_Status", "\"Status\" IN\n('Pending', 'Processing', 'Delivered', 'Failed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_WorkspaceInvitationDeliveries_WorkspaceInvitations_Invitati~",
                        column: x => x.InvitationId,
                        principalTable: "WorkspaceInvitations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitationDeliveries_CancelledAt",
                table: "WorkspaceInvitationDeliveries",
                column: "CancelledAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitationDeliveries_DeliveredAt",
                table: "WorkspaceInvitationDeliveries",
                column: "DeliveredAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitationDeliveries_FailedAt",
                table: "WorkspaceInvitationDeliveries",
                column: "FailedAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitationDeliveries_Lease",
                table: "WorkspaceInvitationDeliveries",
                columns: new[] { "Status", "LeaseExpiresAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceInvitationDeliveries_Queue",
                table: "WorkspaceInvitationDeliveries",
                columns: new[] { "Status", "NextAttemptAt", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_WorkspaceInvitationDeliveries_InvitationId",
                table: "WorkspaceInvitationDeliveries",
                column: "InvitationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkspaceInvitationDeliveries");
        }
    }
}
