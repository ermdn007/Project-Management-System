using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskEditorsAndProfileFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskItemUser_Tasks_TaskItemId",
                table: "TaskItemUser");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskItemUser_Users_AssigneesId",
                table: "TaskItemUser");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskItemUser",
                table: "TaskItemUser");

            migrationBuilder.RenameTable(
                name: "TaskItemUser",
                newName: "TaskAssignees");

            migrationBuilder.RenameIndex(
                name: "IX_TaskItemUser_TaskItemId",
                table: "TaskAssignees",
                newName: "IX_TaskAssignees_TaskItemId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskAssignees",
                table: "TaskAssignees",
                columns: new[] { "AssigneesId", "TaskItemId" });

            migrationBuilder.CreateTable(
                name: "TaskEditors",
                columns: table => new
                {
                    EditorsId = table.Column<int>(type: "INTEGER", nullable: false),
                    TaskItem1Id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskEditors", x => new { x.EditorsId, x.TaskItem1Id });
                    table.ForeignKey(
                        name: "FK_TaskEditors_Tasks_TaskItem1Id",
                        column: x => x.TaskItem1Id,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskEditors_Users_EditorsId",
                        column: x => x.EditorsId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaskEditors_TaskItem1Id",
                table: "TaskEditors",
                column: "TaskItem1Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskAssignees_Tasks_TaskItemId",
                table: "TaskAssignees",
                column: "TaskItemId",
                principalTable: "Tasks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskAssignees_Users_AssigneesId",
                table: "TaskAssignees",
                column: "AssigneesId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskAssignees_Tasks_TaskItemId",
                table: "TaskAssignees");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskAssignees_Users_AssigneesId",
                table: "TaskAssignees");

            migrationBuilder.DropTable(
                name: "TaskEditors");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskAssignees",
                table: "TaskAssignees");

            migrationBuilder.RenameTable(
                name: "TaskAssignees",
                newName: "TaskItemUser");

            migrationBuilder.RenameIndex(
                name: "IX_TaskAssignees_TaskItemId",
                table: "TaskItemUser",
                newName: "IX_TaskItemUser_TaskItemId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskItemUser",
                table: "TaskItemUser",
                columns: new[] { "AssigneesId", "TaskItemId" });

            migrationBuilder.AddForeignKey(
                name: "FK_TaskItemUser_Tasks_TaskItemId",
                table: "TaskItemUser",
                column: "TaskItemId",
                principalTable: "Tasks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskItemUser_Users_AssigneesId",
                table: "TaskItemUser",
                column: "AssigneesId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
