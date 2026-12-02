using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleWorkspaceOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                LOCK TABLE "WorkspaceMemberships"
                    IN SHARE MODE;

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM "WorkspaceMemberships"
                        WHERE "Role" = 'Owner'
                        GROUP BY "WorkspaceId"
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION
                            'Single-owner migration blocked: duplicate workspace owners exist.';
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "UX_WorkspaceMemberships_SingleOwner",
                table: "WorkspaceMemberships",
                column: "WorkspaceId",
                unique: true,
                filter: "\"Role\" = 'Owner'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_WorkspaceMemberships_SingleOwner",
                table: "WorkspaceMemberships");
        }
    }
}
