using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Tasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeletedByUserId",
                table: "Tasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "RoutineWorkLogs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeletedByUserId",
                table: "RoutineWorkLogs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "CustomRows",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "CustomColumns",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_DeletedByUserId",
                table: "Tasks",
                column: "DeletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutineWorkLogs_DeletedByUserId",
                table: "RoutineWorkLogs",
                column: "DeletedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_RoutineWorkLogs_Users_DeletedByUserId",
                table: "RoutineWorkLogs",
                column: "DeletedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Users_DeletedByUserId",
                table: "Tasks",
                column: "DeletedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoutineWorkLogs_Users_DeletedByUserId",
                table: "RoutineWorkLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Users_DeletedByUserId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_DeletedByUserId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_RoutineWorkLogs_DeletedByUserId",
                table: "RoutineWorkLogs");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "RoutineWorkLogs");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "RoutineWorkLogs");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "CustomRows");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "CustomColumns");
        }
    }
}
