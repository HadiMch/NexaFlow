using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletionRequestedAt",
                table: "Workspaces",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletionRequestedByUserId",
                table: "Workspaces",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LifecycleStatus",
                table: "Workspaces",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PurgeEligibleAt",
                table: "Workspaces",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_Lifecycle_PurgeEligibility",
                table: "Workspaces",
                columns: new[] { "LifecycleStatus", "PurgeEligibleAt" },
                filter: "\"LifecycleStatus\" = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Workspaces_LifecycleState",
                table: "Workspaces",
                sql: "(\n    \"LifecycleStatus\" = 0 AND\n    \"DeletionRequestedAt\" IS NULL AND\n    \"PurgeEligibleAt\" IS NULL AND\n    \"DeletionRequestedByUserId\" IS NULL\n)\nOR\n(\n    \"LifecycleStatus\" = 1 AND\n    \"DeletionRequestedAt\" IS NOT NULL AND\n    \"PurgeEligibleAt\" IS NOT NULL AND\n    \"PurgeEligibleAt\" > \"DeletionRequestedAt\" AND\n    \"DeletionRequestedByUserId\" IS NOT NULL AND\n    length(btrim(\"DeletionRequestedByUserId\")) > 0\n)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Workspaces_Lifecycle_PurgeEligibility",
                table: "Workspaces");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Workspaces_LifecycleState",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "DeletionRequestedAt",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "DeletionRequestedByUserId",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "LifecycleStatus",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "PurgeEligibleAt",
                table: "Workspaces");
        }
    }
}
