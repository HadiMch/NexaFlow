using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalAuthenticationSecurityEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents",
                sql: "\"Type\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_Type",
                table: "AccountSecurityEvents",
                sql: "\"Type\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18)");
        }
    }
}
