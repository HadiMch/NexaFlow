using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class StrengthenAccountSecurityEventConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_AffectedSessionCount",
                table: "AccountSecurityEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_AffectedSessionCount",
                table: "AccountSecurityEvents",
                sql: "(\"Type\" = 5 AND \"AffectedSessionCount\" IS NOT NULL AND \"AffectedSessionCount\" >= 0) OR (\"Type\" <> 5 AND \"AffectedSessionCount\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountSecurityEvents_AffectedSessionCount",
                table: "AccountSecurityEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountSecurityEvents_AffectedSessionCount",
                table: "AccountSecurityEvents",
                sql: "\"AffectedSessionCount\" IS NULL OR (\"Type\" = 5 AND \"AffectedSessionCount\" >= 0)");
        }
    }
}
