using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class MoveTaskNotesToWorkLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Notes moved from being task-scoped to work-log-scoped; the feature just
            // shipped this session so there's no real data to preserve across the pivot.
            migrationBuilder.Sql("DELETE FROM TaskNotes;");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskNotes_Tasks_TaskItemId",
                table: "TaskNotes");

            migrationBuilder.RenameColumn(
                name: "TaskItemId",
                table: "TaskNotes",
                newName: "RoutineWorkLogId");

            migrationBuilder.RenameIndex(
                name: "IX_TaskNotes_TaskItemId",
                table: "TaskNotes",
                newName: "IX_TaskNotes_RoutineWorkLogId");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskNotes_RoutineWorkLogs_RoutineWorkLogId",
                table: "TaskNotes",
                column: "RoutineWorkLogId",
                principalTable: "RoutineWorkLogs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskNotes_RoutineWorkLogs_RoutineWorkLogId",
                table: "TaskNotes");

            migrationBuilder.RenameColumn(
                name: "RoutineWorkLogId",
                table: "TaskNotes",
                newName: "TaskItemId");

            migrationBuilder.RenameIndex(
                name: "IX_TaskNotes_RoutineWorkLogId",
                table: "TaskNotes",
                newName: "IX_TaskNotes_TaskItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskNotes_Tasks_TaskItemId",
                table: "TaskNotes",
                column: "TaskItemId",
                principalTable: "Tasks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
