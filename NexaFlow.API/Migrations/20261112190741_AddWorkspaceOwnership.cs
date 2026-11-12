using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaFlow.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "Products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "Customers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkspaceId",
                table: "BusinessTasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_WorkspaceId",
                table: "Products",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_WorkspaceId",
                table: "Customers",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessTasks_WorkspaceId",
                table: "BusinessTasks",
                column: "WorkspaceId");

            migrationBuilder.AddForeignKey(
                name: "FK_BusinessTasks_Workspaces_WorkspaceId",
                table: "BusinessTasks",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_Workspaces_WorkspaceId",
                table: "Customers",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Workspaces_WorkspaceId",
                table: "Products",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BusinessTasks_Workspaces_WorkspaceId",
                table: "BusinessTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_Customers_Workspaces_WorkspaceId",
                table: "Customers");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Workspaces_WorkspaceId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_WorkspaceId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Customers_WorkspaceId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_BusinessTasks_WorkspaceId",
                table: "BusinessTasks");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "BusinessTasks");
        }
    }
}
