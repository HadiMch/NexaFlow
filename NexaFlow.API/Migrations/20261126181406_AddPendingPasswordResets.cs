using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingPasswordResets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PendingPasswordResets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    OriginalEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyStamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingPasswordResets", x => x.Id);
                    table.CheckConstraint("CK_PendingPasswordResets_CancelledAt", "\"CancelledAt\" IS NULL OR\n\"CancelledAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_PendingPasswordResets_ConsumedAt", "\"ConsumedAt\" IS NULL OR\n(\n    \"ConsumedAt\" >= \"CreatedAt\"\n    AND \"ConsumedAt\" < \"ExpiresAt\"\n)");
                    table.CheckConstraint("CK_PendingPasswordResets_Expiration", "\"ExpiresAt\" > \"CreatedAt\"");
                    table.CheckConstraint("CK_PendingPasswordResets_Identifiers", "\"Id\" <> '00000000-0000-0000-0000-000000000000'\nAND\n\"ConcurrencyStamp\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_PendingPasswordResets_TerminalState", "\"ConsumedAt\" IS NULL OR \"CancelledAt\" IS NULL");
                    table.CheckConstraint("CK_PendingPasswordResets_TokenHash", "\"TokenHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_PendingPasswordResets_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PendingPasswordResets_ExpiresAt",
                table: "PendingPasswordResets",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_PendingPasswordResets_UserId",
                table: "PendingPasswordResets",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_PendingPasswordResets_ActiveUser",
                table: "PendingPasswordResets",
                column: "UserId",
                unique: true,
                filter: "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PendingPasswordResets");
        }
    }
}
