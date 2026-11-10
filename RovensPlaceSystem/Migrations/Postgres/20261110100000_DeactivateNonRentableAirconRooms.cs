using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations.Postgres;

public partial class DeactivateNonRentableAirconRooms : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(table: "AccommodationUnits", keyColumn: "Id", keyValue: 14, column: "IsActive", value: false);
        migrationBuilder.UpdateData(table: "AccommodationUnits", keyColumn: "Id", keyValue: 15, column: "IsActive", value: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(table: "AccommodationUnits", keyColumn: "Id", keyValue: 14, column: "IsActive", value: true);
        migrationBuilder.UpdateData(table: "AccommodationUnits", keyColumn: "Id", keyValue: 15, column: "IsActive", value: true);
    }
}
