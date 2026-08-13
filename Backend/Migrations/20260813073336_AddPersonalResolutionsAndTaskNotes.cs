using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonalResolutionsAndTaskNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoutineWorkLogAssignees",
                columns: table => new
                {
                    AssigneesId = table.Column<int>(type: "INTEGER", nullable: false),
                    RoutineWorkLogId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoutineWorkLogAssignees", x => new { x.AssigneesId, x.RoutineWorkLogId });
                    table.ForeignKey(
                        name: "FK_RoutineWorkLogAssignees_RoutineWorkLogs_RoutineWorkLogId",
                        column: x => x.RoutineWorkLogId,
                        principalTable: "RoutineWorkLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RoutineWorkLogAssignees_Users_AssigneesId",
                        column: x => x.AssigneesId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoutineWorkLogResolutions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RoutineWorkLogId = table.Column<int>(type: "INTEGER", nullable: false),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    IsResolved = table.Column<bool>(type: "INTEGER", nullable: false),
                    Report = table.Column<string>(type: "TEXT", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoutineWorkLogResolutions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoutineWorkLogResolutions_RoutineWorkLogs_RoutineWorkLogId",
                        column: x => x.RoutineWorkLogId,
                        principalTable: "RoutineWorkLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RoutineWorkLogResolutions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaskNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    Content = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskNotes_Tasks_TaskItemId",
                        column: x => x.TaskItemId,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskNotes_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaskResolutions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    IsResolved = table.Column<bool>(type: "INTEGER", nullable: false),
                    Report = table.Column<string>(type: "TEXT", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskResolutions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskResolutions_Tasks_TaskItemId",
                        column: x => x.TaskItemId,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskResolutions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RoutineWorkLogAssignees_RoutineWorkLogId",
                table: "RoutineWorkLogAssignees",
                column: "RoutineWorkLogId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutineWorkLogResolutions_RoutineWorkLogId_UserId",
                table: "RoutineWorkLogResolutions",
                columns: new[] { "RoutineWorkLogId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoutineWorkLogResolutions_UserId",
                table: "RoutineWorkLogResolutions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskNotes_CreatedByUserId",
                table: "TaskNotes",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskNotes_TaskItemId",
                table: "TaskNotes",
                column: "TaskItemId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskResolutions_TaskItemId_UserId",
                table: "TaskResolutions",
                columns: new[] { "TaskItemId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskResolutions_UserId",
                table: "TaskResolutions",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoutineWorkLogAssignees");

            migrationBuilder.DropTable(
                name: "RoutineWorkLogResolutions");

            migrationBuilder.DropTable(
                name: "TaskNotes");

            migrationBuilder.DropTable(
                name: "TaskResolutions");
        }
    }
}
