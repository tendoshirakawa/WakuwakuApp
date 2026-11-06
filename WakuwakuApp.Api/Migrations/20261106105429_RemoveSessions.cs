using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WakuwakuApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clicks_Sessions_SessionId",
                table: "Clicks");

            migrationBuilder.DropTable(
                name: "Sessions");

            migrationBuilder.DropIndex(
                name: "IX_Clicks_SessionId_ClickedAt",
                table: "Clicks");

            migrationBuilder.DropColumn(
                name: "SessionId",
                table: "Clicks");

            migrationBuilder.CreateIndex(
                name: "IX_Clicks_ClickedAt",
                table: "Clicks",
                column: "ClickedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Clicks_ClickedAt",
                table: "Clicks");

            migrationBuilder.AddColumn<int>(
                name: "SessionId",
                table: "Clicks",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "Sessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Sessions",
                columns: new[] { "Id", "EndedAt", "Name", "StartedAt" },
                values: new object[] { 1, null, "デモセッション", new DateTime(2026, 11, 5, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.CreateIndex(
                name: "IX_Clicks_SessionId_ClickedAt",
                table: "Clicks",
                columns: new[] { "SessionId", "ClickedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Clicks_Sessions_SessionId",
                table: "Clicks",
                column: "SessionId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
