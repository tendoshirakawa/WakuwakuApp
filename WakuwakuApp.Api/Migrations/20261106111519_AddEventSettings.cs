using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WakuwakuApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddEventSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EventSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GraphStartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GraphEndAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventSettings", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "EventSettings",
                columns: new[] { "Id", "GraphEndAt", "GraphStartAt" },
                values: new object[] { 1, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventSettings");
        }
    }
}
