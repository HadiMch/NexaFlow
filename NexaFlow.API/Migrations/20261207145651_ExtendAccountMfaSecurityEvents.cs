using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class ExtendAccountMfaSecurityEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications",
                sql: "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset', 'MfaEnabled', 'MfaDisabled', 'MfaRecoveryCodesRegenerated')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents",
                sql: "\"Type\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications",
                sql: "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents",
                sql: "\"Type\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9)");
        }
    }
}
