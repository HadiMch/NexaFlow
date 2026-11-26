using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountSecurityNotificationOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountSecurityNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    LeaseExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSecurityNotifications", x => x.Id);
                    table.CheckConstraint("CK_AccountSecurityNotifications_AttemptCount", "\"AttemptCount\" >= 0");
                    table.CheckConstraint("CK_AccountSecurityNotifications_DeliveredAt", "(\r\n    \"Status\" = 'Delivered'\r\n    AND \"DeliveredAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" <> 'Delivered'\r\n    AND \"DeliveredAt\" IS NULL\r\n)");
                    table.CheckConstraint("CK_AccountSecurityNotifications_FailedAt", "(\r\n    \"Status\" = 'Failed'\r\n    AND \"FailedAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" <> 'Failed'\r\n    AND \"FailedAt\" IS NULL\r\n)");
                    table.CheckConstraint("CK_AccountSecurityNotifications_Lease", "(\r\n    \"Status\" = 'Processing'\r\n    AND \"LeaseId\" IS NOT NULL\r\n    AND \"LeaseExpiresAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" <> 'Processing'\r\n    AND \"LeaseId\" IS NULL\r\n    AND \"LeaseExpiresAt\" IS NULL\r\n)");
                    table.CheckConstraint("CK_AccountSecurityNotifications_NextAttempt", "\"NextAttemptAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_AccountSecurityNotifications_Status", "\"Status\" IN ('Pending', 'Processing', 'Delivered', 'Failed')");
                    table.CheckConstraint("CK_AccountSecurityNotifications_Type", "\"Type\" IN ('EmailChanged')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_DeliveryQueue",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_ExpiredLease",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "LeaseExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_UserId",
                table: "AccountSecurityNotifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_AccountSecurityNotifications_Type_EventId",
                table: "AccountSecurityNotifications",
                columns: new[] { "Type", "EventId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountSecurityNotifications");
        }
    }
}
