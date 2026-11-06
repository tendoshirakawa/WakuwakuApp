using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WakuwakuApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddViewerCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ViewerCount",
                table: "EventSettings",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "EventSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "ViewerCount",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ViewerCount",
                table: "EventSettings");
        }
    }
}
