using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WakuwakuApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFourthSegment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Segments",
                columns: new[] { "Id", "Color", "EndedAt", "Name", "StartedAt" },
                values: new object[] { 4, "#4cb782", null, "セッション4", null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Segments",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}
