using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountLockoutEventMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LockoutEnd",
                table: "AccountSecurityEvents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityEvents_UserId_LockoutEnd",
                table: "AccountSecurityEvents",
                columns: new[] { "UserId", "LockoutEnd" },
                unique: true,
                filter: "\"Type\" = 9 AND \"LockoutEnd\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_LockoutEnd",
                table: "AccountSecurityEvents",
                sql: "(\"Type\" = 9 AND \"LockoutEnd\" IS NOT NULL) OR (\"Type\" <> 9 AND \"LockoutEnd\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountSecurityEvents_UserId_LockoutEnd",
                table: "AccountSecurityEvents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_LockoutEnd",
                table: "AccountSecurityEvents");

            migrationBuilder.DropColumn(
                name: "LockoutEnd",
                table: "AccountSecurityEvents");
        }
    }
}
