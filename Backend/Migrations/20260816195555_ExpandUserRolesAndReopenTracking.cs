using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class ExpandUserRolesAndReopenTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Role enum used to be { Admin = 0, Employee = 1 }. It is now
            // { Admin = 0, TamYetki = 1, CalismaYetkisi = 2, Ziyaretci = 3 }.
            // Map existing users onto the new values before the CanCreate column
            // (which the mapping depends on) is dropped: Admin stays Admin,
            // Employees with CanCreate become Tam Yetki, the rest become Çalışma Yetkisi.
            migrationBuilder.Sql(@"
                UPDATE Users
                SET Role = CASE
                    WHEN Role = 0 THEN 0
                    WHEN CanCreate = 1 THEN 1
                    ELSE 2
                END;
            ");

            migrationBuilder.DropColumn(
                name: "CanCreate",
                table: "Users");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReopenedAt",
                table: "Tasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReopenedByUserId",
                table: "Tasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReopenedAt",
                table: "RoutineWorkLogs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReopenedByUserId",
                table: "RoutineWorkLogs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_ReopenedByUserId",
                table: "Tasks",
                column: "ReopenedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutineWorkLogs_ReopenedByUserId",
                table: "RoutineWorkLogs",
                column: "ReopenedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_RoutineWorkLogs_Users_ReopenedByUserId",
                table: "RoutineWorkLogs",
                column: "ReopenedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Users_ReopenedByUserId",
                table: "Tasks",
                column: "ReopenedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoutineWorkLogs_Users_ReopenedByUserId",
                table: "RoutineWorkLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Users_ReopenedByUserId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_ReopenedByUserId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_RoutineWorkLogs_ReopenedByUserId",
                table: "RoutineWorkLogs");

            migrationBuilder.DropColumn(
                name: "ReopenedAt",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ReopenedByUserId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ReopenedAt",
                table: "RoutineWorkLogs");

            migrationBuilder.DropColumn(
                name: "ReopenedByUserId",
                table: "RoutineWorkLogs");

            migrationBuilder.AddColumn<bool>(
                name: "CanCreate",
                table: "Users",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }
    }
}
