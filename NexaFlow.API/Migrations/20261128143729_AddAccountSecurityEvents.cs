using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountSecurityEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountSecurityEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    AffectedSessionCount = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSecurityEvents", x => x.Id);
                    table.CheckConstraint("CK_AccountSecurityEvents_AffectedSessionCount", "\"AffectedSessionCount\" IS NULL OR (\"Type\" = 5 AND \"AffectedSessionCount\" >= 0)");
                    table.CheckConstraint("CK_AccountSecurityEvents_Identifier", "\"Id\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_AccountSecurityEvents_SessionIdentifier", "\"SessionId\" IS NULL OR \"SessionId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_AccountSecurityEvents_Type", "\"Type\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9)");
                    table.ForeignKey(
                        name: "FK_AccountSecurityEvents_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityEvents_OccurredAt",
                table: "AccountSecurityEvents",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_AccountSecurityEvents_UserId_OccurredAt_Id",
                table: "AccountSecurityEvents",
                columns: new[] { "UserId", "OccurredAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountSecurityEvents");
        }
    }
}
