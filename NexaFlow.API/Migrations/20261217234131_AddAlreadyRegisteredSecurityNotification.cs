using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAlreadyRegisteredSecurityNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications",
                sql: "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset', 'MfaEnabled', 'MfaDisabled', 'MfaRecoveryCodesRegenerated', 'AlreadyRegistered')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications",
                sql: "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset', 'MfaEnabled', 'MfaDisabled', 'MfaRecoveryCodesRegenerated')");
        }
    }
}
