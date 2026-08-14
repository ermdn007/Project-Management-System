using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddNoteSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "TaskNotes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeletedByUserId",
                table: "TaskNotes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "TaskGeneralNotes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeletedByUserId",
                table: "TaskGeneralNotes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskNotes_DeletedByUserId",
                table: "TaskNotes",
                column: "DeletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskGeneralNotes_DeletedByUserId",
                table: "TaskGeneralNotes",
                column: "DeletedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskGeneralNotes_Users_DeletedByUserId",
                table: "TaskGeneralNotes",
                column: "DeletedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskNotes_Users_DeletedByUserId",
                table: "TaskNotes",
                column: "DeletedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskGeneralNotes_Users_DeletedByUserId",
                table: "TaskGeneralNotes");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskNotes_Users_DeletedByUserId",
                table: "TaskNotes");

            migrationBuilder.DropIndex(
                name: "IX_TaskNotes_DeletedByUserId",
                table: "TaskNotes");

            migrationBuilder.DropIndex(
                name: "IX_TaskGeneralNotes_DeletedByUserId",
                table: "TaskGeneralNotes");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "TaskNotes");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "TaskNotes");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "TaskGeneralNotes");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "TaskGeneralNotes");
        }
    }
}
