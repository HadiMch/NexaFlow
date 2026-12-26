using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalAuthenticationOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExternalAuthenticationOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Purpose = table.Column<int>(type: "integer", nullable: false),
                    StateHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BrowserBindingHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SecurityStamp = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RememberMe = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ReturnPath = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalAuthenticationOperations", x => x.Id);
                    table.CheckConstraint("CK_ExternalAuthOperations_BrowserHash", "\"BrowserBindingHash\" ~ '^[A-F0-9]{64}$'");
                    table.CheckConstraint("CK_ExternalAuthOperations_Consumption", "\"ConsumedAt\" IS NULL OR (\"ConsumedAt\" >= \"CreatedAt\" AND \"ConsumedAt\" < \"ExpiresAt\")");
                    table.CheckConstraint("CK_ExternalAuthOperations_Context", "(\"Purpose\" = 3 AND \"UserId\" IS NOT NULL AND LENGTH(\"UserId\") > 0 AND \"SessionId\" IS NOT NULL AND \"SessionId\" <> '00000000-0000-0000-0000-000000000000' AND \"SecurityStamp\" IS NOT NULL AND LENGTH(\"SecurityStamp\") > 0 AND NOT \"RememberMe\") OR (\"Purpose\" IN (1, 2) AND \"UserId\" IS NULL AND \"SessionId\" IS NULL AND \"SecurityStamp\" IS NULL)");
                    table.CheckConstraint("CK_ExternalAuthOperations_Expiration", "\"ExpiresAt\" > \"CreatedAt\" AND \"ExpiresAt\" <= \"CreatedAt\" + INTERVAL '5 minutes'");
                    table.CheckConstraint("CK_ExternalAuthOperations_Identifier", "\"Id\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_ExternalAuthOperations_Provider", "\"Provider\" IN ('Google', 'Microsoft')");
                    table.CheckConstraint("CK_ExternalAuthOperations_Purpose", "\"Purpose\" IN (1, 2, 3)");
                    table.CheckConstraint("CK_ExternalAuthOperations_StateHash", "\"StateHash\" ~ '^[A-F0-9]{64}$'");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExternalAuthenticationOperations_ExpiresAt",
                table: "ExternalAuthenticationOperations",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalAuthenticationOperations_StateHash",
                table: "ExternalAuthenticationOperations",
                column: "StateHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExternalAuthenticationOperations_UserId_Purpose_ExpiresAt",
                table: "ExternalAuthenticationOperations",
                columns: new[] { "UserId", "Purpose", "ExpiresAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExternalAuthenticationOperations");
        }
    }
}
