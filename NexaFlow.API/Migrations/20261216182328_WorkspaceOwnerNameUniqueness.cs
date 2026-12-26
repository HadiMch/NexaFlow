using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class WorkspaceOwnerNameUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedWorkspaceName",
                table: "WorkspaceMemberships",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "WorkspaceMemberships" AS membership
                SET "NormalizedWorkspaceName" = upper(
                    normalize(
                        btrim(
                            workspace."Name",
                            U&' \0009\000A\000B\000C\000D\0085\00A0\1680\2000\2001\2002\2003\2004\2005\2006\2007\2008\2009\200A\2028\2029\202F\205F\3000'
                        ),
                        NFKC
                    )
                )
                FROM "Workspaces" AS workspace
                WHERE membership."WorkspaceId" = workspace."Id"
                  AND membership."Role" = 'Owner';
                """);

            migrationBuilder.CreateIndex(
                name: "UX_WorkspaceMemberships_Owner_NormalizedName",
                table: "WorkspaceMemberships",
                columns: new[] { "UserId", "NormalizedWorkspaceName" },
                unique: true,
                filter: "\"Role\" = 'Owner' AND \"NormalizedWorkspaceName\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_WorkspaceMemberships_Owner_NormalizedName",
                table: "WorkspaceMemberships");

            migrationBuilder.DropColumn(
                name: "NormalizedWorkspaceName",
                table: "WorkspaceMemberships");
        }
    }
}
