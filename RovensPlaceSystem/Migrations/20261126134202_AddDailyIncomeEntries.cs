using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyIncomeEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DailyIncomeEntries",
                columns: table => new
                {
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Received = table.Column<decimal>(type: "TEXT", precision: 11, scale: 2, nullable: false),
                    Refunded = table.Column<decimal>(type: "TEXT", precision: 11, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyIncomeEntries", x => x.Date);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailyIncomeEntries");
        }
    }
}
