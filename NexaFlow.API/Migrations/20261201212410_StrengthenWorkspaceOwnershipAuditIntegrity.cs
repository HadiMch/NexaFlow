using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class StrengthenWorkspaceOwnershipAuditIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkspaceOwnershipTransferAuditEvents_Workspaces_WorkspaceId",
                table: "WorkspaceOwnershipTransferAuditEvents");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_WorkspaceOwnershipTransfers_WorkspaceId_Id",
                table: "WorkspaceOwnershipTransfers",
                columns: new[] { "WorkspaceId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceOwnershipTransferAuditEvents_WorkspaceId_TransferId",
                table: "WorkspaceOwnershipTransferAuditEvents",
                columns: new[] { "WorkspaceId", "TransferId" });

            migrationBuilder.AddForeignKey(
                name: "FK_OwnershipAudit_Workspace_Transfer",
                table: "WorkspaceOwnershipTransferAuditEvents",
                columns: new[] { "WorkspaceId", "TransferId" },
                principalTable: "WorkspaceOwnershipTransfers",
                principalColumns: new[] { "WorkspaceId", "Id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OwnershipAudit_Workspace_Transfer",
                table: "WorkspaceOwnershipTransferAuditEvents");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_WorkspaceOwnershipTransfers_WorkspaceId_Id",
                table: "WorkspaceOwnershipTransfers");

            migrationBuilder.DropIndex(
                name: "IX_WorkspaceOwnershipTransferAuditEvents_WorkspaceId_TransferId",
                table: "WorkspaceOwnershipTransferAuditEvents");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkspaceOwnershipTransferAuditEvents_Workspaces_WorkspaceId",
                table: "WorkspaceOwnershipTransferAuditEvents",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
