using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskIsRoutine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRoutine",
                table: "Tasks",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                "UPDATE Tasks SET IsRoutine = 1 WHERE StatusId = (SELECT Id FROM Statuses WHERE Name = 'Rutin')");

            migrationBuilder.Sql(
                "DELETE FROM CustomCells WHERE RowId IN (SELECT Id FROM CustomRows WHERE TaskItemId IN (SELECT Id FROM Tasks WHERE StatusId = (SELECT Id FROM Statuses WHERE Name = 'Rutin')))");
            migrationBuilder.Sql(
                "DELETE FROM CustomColumns WHERE TaskItemId IN (SELECT Id FROM Tasks WHERE StatusId = (SELECT Id FROM Statuses WHERE Name = 'Rutin'))");
            migrationBuilder.Sql(
                "DELETE FROM CustomRows WHERE TaskItemId IN (SELECT Id FROM Tasks WHERE StatusId = (SELECT Id FROM Statuses WHERE Name = 'Rutin'))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRoutine",
                table: "Tasks");
        }
    }
}
