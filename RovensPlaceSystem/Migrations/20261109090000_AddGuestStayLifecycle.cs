using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace RovensPlaceSystem.Migrations;
public partial class AddGuestStayLifecycle : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(name: "NeedsCleaning", table: "AccommodationUnits", type: "INTEGER", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<DateTime>(name: "CheckedInAtUtc", table: "Reservations", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "CheckedOutAtUtc", table: "Reservations", type: "TEXT", nullable: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "NeedsCleaning", table: "AccommodationUnits");
        migrationBuilder.DropColumn(name: "CheckedInAtUtc", table: "Reservations");
        migrationBuilder.DropColumn(name: "CheckedOutAtUtc", table: "Reservations");
    }
}