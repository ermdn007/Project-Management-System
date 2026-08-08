using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddSubTableSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParentRowId",
                table: "CustomRows",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ParentRowId",
                table: "CustomColumns",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomRows_ParentRowId",
                table: "CustomRows",
                column: "ParentRowId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomColumns_ParentRowId",
                table: "CustomColumns",
                column: "ParentRowId");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomColumns_CustomRows_ParentRowId",
                table: "CustomColumns",
                column: "ParentRowId",
                principalTable: "CustomRows",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomRows_CustomRows_ParentRowId",
                table: "CustomRows",
                column: "ParentRowId",
                principalTable: "CustomRows",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustomColumns_CustomRows_ParentRowId",
                table: "CustomColumns");

            migrationBuilder.DropForeignKey(
                name: "FK_CustomRows_CustomRows_ParentRowId",
                table: "CustomRows");

            migrationBuilder.DropIndex(
                name: "IX_CustomRows_ParentRowId",
                table: "CustomRows");

            migrationBuilder.DropIndex(
                name: "IX_CustomColumns_ParentRowId",
                table: "CustomColumns");

            migrationBuilder.DropColumn(
                name: "ParentRowId",
                table: "CustomRows");

            migrationBuilder.DropColumn(
                name: "ParentRowId",
                table: "CustomColumns");
        }
    }
}
