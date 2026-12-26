using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class WorkspacePreferencesAndOwnershipNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications");

            migrationBuilder.AddColumn<Guid>(
                name: "PreferredWorkspaceId",
                table: "AspNetUsers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications",
                sql: "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset', 'MfaEnabled', 'MfaDisabled', 'MfaRecoveryCodesRegenerated', 'AlreadyRegistered', 'WorkspaceOwnershipRequested')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications");

            migrationBuilder.DropColumn(
                name: "PreferredWorkspaceId",
                table: "AspNetUsers");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityNotifications_Type",
                table: "AccountSecurityNotifications",
                sql: "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset', 'MfaEnabled', 'MfaDisabled', 'MfaRecoveryCodesRegenerated', 'AlreadyRegistered')");
        }
    }
}
