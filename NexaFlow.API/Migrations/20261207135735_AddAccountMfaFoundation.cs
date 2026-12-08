using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountMfaFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountMfaAuthenticators",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false),
                    ProtectedKey = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    EnrollmentSecurityStamp = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EnrollmentSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EnrollmentExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EnabledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastAcceptedTimeStep = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountMfaAuthenticators", x => x.UserId);
                    table.CheckConstraint("CK_MfaAuthenticator_Enabled", "\"EnabledAt\" IS NULL OR (\"EnabledAt\" >= \"CreatedAt\" AND \"EnabledAt\" < \"EnrollmentExpiresAt\")");
                    table.CheckConstraint("CK_MfaAuthenticator_Expiration", "\"EnrollmentExpiresAt\" > \"CreatedAt\"");
                    table.CheckConstraint("CK_MfaAuthenticator_Key", "length(btrim(\"ProtectedKey\")) > 0");
                    table.CheckConstraint("CK_MfaAuthenticator_Session", "\"EnrollmentSessionId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_MfaAuthenticator_Stamp", "length(btrim(\"EnrollmentSecurityStamp\")) > 0");
                    table.CheckConstraint("CK_MfaAuthenticator_State", "(\"EnabledAt\" IS NULL AND \"LastAcceptedTimeStep\" IS NULL) OR (\"EnabledAt\" IS NOT NULL AND \"LastAcceptedTimeStep\" IS NOT NULL)");
                    table.CheckConstraint("CK_MfaAuthenticator_TimeStep", "\"LastAcceptedTimeStep\" IS NULL OR \"LastAcceptedTimeStep\" >= 0");
                    table.ForeignKey(
                        name: "FK_AccountMfaAuthenticators_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AccountMfaChallenges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SecurityStamp = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FailedAttempts = table.Column<int>(type: "integer", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountMfaChallenges", x => x.Id);
                    table.CheckConstraint("CK_MfaChallenge_Attempts", "\"FailedAttempts\" BETWEEN 0 AND 5");
                    table.CheckConstraint("CK_MfaChallenge_Cancellation", "\"CancelledAt\" IS NULL OR \"CancelledAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_MfaChallenge_Consumption", "\"ConsumedAt\" IS NULL OR (\"ConsumedAt\" >= \"CreatedAt\" AND \"ConsumedAt\" < \"ExpiresAt\" AND \"FailedAttempts\" < 5)");
                    table.CheckConstraint("CK_MfaChallenge_Expiration", "\"ExpiresAt\" > \"CreatedAt\"");
                    table.CheckConstraint("CK_MfaChallenge_Identifier", "\"Id\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_MfaChallenge_Stamp", "length(btrim(\"SecurityStamp\")) > 0");
                    table.CheckConstraint("CK_MfaChallenge_TerminalState", "\"ConsumedAt\" IS NULL OR \"CancelledAt\" IS NULL");
                    table.CheckConstraint("CK_MfaChallenge_TokenHash", "\"TokenHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_AccountMfaChallenges_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AccountMfaRecoveryCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountMfaRecoveryCodes", x => x.Id);
                    table.CheckConstraint("CK_MfaRecoveryCode_Consumption", "\"ConsumedAt\" IS NULL OR \"ConsumedAt\" >= \"CreatedAt\"");
                    table.CheckConstraint("CK_MfaRecoveryCode_Hash", "\"CodeHash\" ~ '^[0-9A-F]{64}$'");
                    table.CheckConstraint("CK_MfaRecoveryCode_Identifier", "\"Id\" <> '00000000-0000-0000-0000-000000000000'");
                    table.ForeignKey(
                        name: "FK_AccountMfaRecoveryCodes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountMfaChallenges_ExpiresAt",
                table: "AccountMfaChallenges",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AccountMfaChallenges_TokenHash",
                table: "AccountMfaChallenges",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountMfaChallenges_UserId_ConsumedAt_CancelledAt_ExpiresAt",
                table: "AccountMfaChallenges",
                columns: new[] { "UserId", "ConsumedAt", "CancelledAt", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountMfaRecoveryCodes_UserId_CodeHash",
                table: "AccountMfaRecoveryCodes",
                columns: new[] { "UserId", "CodeHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountMfaRecoveryCodes_UserId_ConsumedAt",
                table: "AccountMfaRecoveryCodes",
                columns: new[] { "UserId", "ConsumedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountMfaAuthenticators");

            migrationBuilder.DropTable(
                name: "AccountMfaChallenges");

            migrationBuilder.DropTable(
                name: "AccountMfaRecoveryCodes");
        }
    }
}
