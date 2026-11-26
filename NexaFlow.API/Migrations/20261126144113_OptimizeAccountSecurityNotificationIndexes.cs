using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class OptimizeAccountSecurityNotificationIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityNotifications_DeliveryQueue",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityNotifications_ExpiredLease",
                table: "AccountSecurityNotifications");

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_DeliveredRetention",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "DeliveredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_DeliveryQueue",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "NextAttemptAt", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_ExpiredLease",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "LeaseExpiresAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_FailedRetention",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "FailedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityNotifications_DeliveredRetention",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityNotifications_DeliveryQueue",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityNotifications_ExpiredLease",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityNotifications_FailedRetention",
                table: "AccountSecurityNotifications");

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_DeliveryQueue",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityNotifications_ExpiredLease",
                table: "AccountSecurityNotifications",
                columns: new[] { "Status", "LeaseExpiresAt" });
        }
    }
}
