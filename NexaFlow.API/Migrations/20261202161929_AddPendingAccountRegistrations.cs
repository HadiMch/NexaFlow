using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingAccountRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PendingAccountRegistrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    WorkspaceName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SecurityStamp = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingAccountRegistrations", x => x.Id);
                    table.CheckConstraint("CK_PendingAccountRegistrations_CancelledAt", "\"CancelledAt\" IS NULL OR\n\"CancelledAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_PendingAccountRegistrations_ConsumedAt", "\"ConsumedAt\" IS NULL OR\n(\n    \"ConsumedAt\" >= \"CreatedAt\"\n    AND \"ConsumedAt\" < \"ExpiresAt\"\n)");
                    table.CheckConstraint("CK_PendingAccountRegistrations_Expiration", "\"ExpiresAt\" > \"CreatedAt\"");
                    table.CheckConstraint("CK_PendingAccountRegistrations_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000'\nAND\n\"ConcurrencyStamp\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_PendingAccountRegistrations_RequiredValues", "length(btrim(\"Email\")) > 0\nAND length(btrim(\"NormalizedEmail\")) > 0\nAND length(btrim(\"WorkspaceName\")) > 0\nAND length(btrim(\"SecurityStamp\")) > 0");
                    table.CheckConstraint("CK_PendingAccountRegistrations_TerminalState", "\"ConsumedAt\" IS NULL OR \"CancelledAt\" IS NULL");
                    table.CheckConstraint("CK_PendingAccountRegistrations_TokenHash", "\"TokenHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_PendingAccountRegistrations_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PendingAccountRegistrations_ExpiresAt",
                table: "PendingAccountRegistrations",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_PendingAccountRegistrations_UserId",
                table: "PendingAccountRegistrations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_PendingAccountRegistrations_ActiveEmail",
                table: "PendingAccountRegistrations",
                column: "NormalizedEmail",
                unique: true,
                filter: "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_PendingAccountRegistrations_ActiveUser",
                table: "PendingAccountRegistrations",
                column: "UserId",
                unique: true,
                filter: "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PendingAccountRegistrations");
        }
    }
}
