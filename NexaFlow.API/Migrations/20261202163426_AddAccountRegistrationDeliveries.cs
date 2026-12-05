using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountRegistrationDeliveries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountRegistrationDeliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_AccountRegistrationDeliveries", x => x.Id);
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_Attempts", "\"AttemptCount\" >= 0");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_CancelledAt", "(\n    \"Status\" = 'Cancelled' AND\n    \"CancelledAt\" IS NOT NULL AND\n    \"CancelledAt\" >= \"CreatedAt\"\n)\nOR\n(\n    \"Status\" <> 'Cancelled' AND\n    \"CancelledAt\" IS NULL\n)");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_DeliveredAt", "(\n    \"Status\" = 'Delivered' AND\n    \"DeliveredAt\" IS NOT NULL AND\n    \"LastAttemptAt\" IS NOT NULL AND\n    \"DeliveredAt\" >= \"LastAttemptAt\"\n)\nOR\n(\n    \"Status\" <> 'Delivered' AND\n    \"DeliveredAt\" IS NULL\n)");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_FailedAt", "(\n    \"Status\" = 'Failed' AND\n    \"FailedAt\" IS NOT NULL AND\n    \"FailedAt\" >= \"CreatedAt\"\n)\nOR\n(\n    \"Status\" <> 'Failed' AND\n    \"FailedAt\" IS NULL\n)");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000' AND\n\"RegistrationId\" <> '00000000-0000-0000-0000-000000000000' AND\n\"ConcurrencyStamp\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_LastAttempt", "(\n    \"AttemptCount\" = 0 AND\n    \"LastAttemptAt\" IS NULL\n)\nOR\n(\n    \"AttemptCount\" > 0 AND\n    \"LastAttemptAt\" IS NOT NULL AND\n    \"LastAttemptAt\" >= \"CreatedAt\"\n)");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_Lease", "(\n    \"Status\" = 'Processing' AND\n    \"LeaseId\" IS NOT NULL AND\n    \"LeaseId\" <> '00000000-0000-0000-0000-000000000000' AND\n    \"LeaseExpiresAt\" IS NOT NULL AND\n    \"LastAttemptAt\" IS NOT NULL AND\n    \"LeaseExpiresAt\" > \"LastAttemptAt\"\n)\nOR\n(\n    \"Status\" <> 'Processing' AND\n    \"LeaseId\" IS NULL AND\n    \"LeaseExpiresAt\" IS NULL\n)");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_NextAttempt", "\"NextAttemptAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_ProtectedToken", "(\n    \"Status\" IN ('Pending', 'Processing') AND\n    \"ProtectedToken\" IS NOT NULL AND\n    length(btrim(\"ProtectedToken\")) > 0\n)\nOR\n(\n    \"Status\" IN ('Delivered', 'Failed', 'Cancelled') AND\n    \"ProtectedToken\" IS NULL\n)");
                    table.CheckConstraint("CK_AccountRegistrationDeliveries_Status", "\"Status\" IN\n('Pending', 'Processing', 'Delivered', 'Failed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_AccountRegistrationDeliveries_PendingAccountRegistrations_R~",
                        column: x => x.RegistrationId,
                        principalTable: "PendingAccountRegistrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountRegistrationDeliveries_CancelledAt",
                table: "AccountRegistrationDeliveries",
                column: "CancelledAt");

            migrationBuilder.CreateIndex(
                name: "IX_AccountRegistrationDeliveries_DeliveredAt",
                table: "AccountRegistrationDeliveries",
                column: "DeliveredAt");

            migrationBuilder.CreateIndex(
                name: "IX_AccountRegistrationDeliveries_FailedAt",
                table: "AccountRegistrationDeliveries",
                column: "FailedAt");

            migrationBuilder.CreateIndex(
                name: "IX_AccountRegistrationDeliveries_Lease",
                table: "AccountRegistrationDeliveries",
                columns: new[] { "Status", "LeaseExpiresAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountRegistrationDeliveries_Queue",
                table: "AccountRegistrationDeliveries",
                columns: new[] { "Status", "NextAttemptAt", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_AccountRegistrationDeliveries_RegistrationId",
                table: "AccountRegistrationDeliveries",
                column: "RegistrationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountRegistrationDeliveries");
        }
    }
}
