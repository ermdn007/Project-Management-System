using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskResolve : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResolved",
                table: "Tasks",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAt",
                table: "Tasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResolvedByUserId",
                table: "Tasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_ResolvedByUserId",
                table: "Tasks",
                column: "ResolvedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Users_ResolvedByUserId",
                table: "Tasks",
                column: "ResolvedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Users_ResolvedByUserId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_ResolvedByUserId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "IsResolved",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ResolvedByUserId",
                table: "Tasks");
        }
    }
}
