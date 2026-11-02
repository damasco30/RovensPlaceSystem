using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RovensPlaceSystem.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class AddRoomMaintenanceAndAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReservationUnitAssignments",
                columns: table => new
                {
                    ReservationId = table.Column<int>(type: "integer", nullable: false),
                    AccommodationUnitId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservationUnitAssignments", x => new { x.ReservationId, x.AccommodationUnitId });
                    table.ForeignKey(
                        name: "FK_ReservationUnitAssignments_AccommodationUnits_Accommodation~",
                        column: x => x.AccommodationUnitId,
                        principalTable: "AccommodationUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReservationUnitAssignments_Reservations_ReservationId",
                        column: x => x.ReservationId,
                        principalTable: "Reservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UnitMaintenances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccommodationUnitId = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Notice = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitMaintenances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnitMaintenances_AccommodationUnits_AccommodationUnitId",
                        column: x => x.AccommodationUnitId,
                        principalTable: "AccommodationUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 1,
                column: "UnitCode",
                value: "SFK-01");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 2,
                column: "UnitCode",
                value: "SFK-02");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 3,
                column: "UnitCode",
                value: "SFK-03");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 4,
                column: "UnitCode",
                value: "SFK-04");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 5,
                column: "UnitCode",
                value: "SFK-05");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "MaximumGuests", "MinimumGuests", "RoomCount", "UnitCode" },
                values: new object[] { 6, 1, 1, "TFK-01 A" });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "MaximumGuests", "MinimumGuests", "RoomCount", "UnitCode" },
                values: new object[] { 6, 1, 1, "TFK-01 B" });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "MaximumGuests", "MinimumGuests" },
                values: new object[] { 10, 1 });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "MaximumGuests", "MinimumGuests" },
                values: new object[] { 10, 1 });

            migrationBuilder.InsertData(
                table: "AccommodationUnits",
                columns: new[] { "Id", "AccommodationTypeId", "IsActive", "MaximumGuests", "MinimumGuests", "RoomCount", "UnitCode" },
                values: new object[,]
                {
                    { 10, 2, true, 6, 1, 1, "TFK-02 A" },
                    { 11, 2, true, 6, 1, 1, "TFK-02 B" },
                    { 12, 3, true, 10, 1, 1, "AC-03" },
                    { 13, 3, true, 10, 1, 1, "AC-04" },
                    { 14, 3, true, 10, 1, 1, "AC-05" },
                    { 15, 3, true, 10, 1, 1, "AC-06" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationUnitAssignments_AccommodationUnitId",
                table: "ReservationUnitAssignments",
                column: "AccommodationUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_UnitMaintenances_AccommodationUnitId_StartDate_EndDate_IsAc~",
                table: "UnitMaintenances",
                columns: new[] { "AccommodationUnitId", "StartDate", "EndDate", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReservationUnitAssignments");

            migrationBuilder.DropTable(
                name: "UnitMaintenances");

            migrationBuilder.DeleteData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 1,
                column: "UnitCode",
                value: "SK-01");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 2,
                column: "UnitCode",
                value: "SK-02");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 3,
                column: "UnitCode",
                value: "SK-03");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 4,
                column: "UnitCode",
                value: "SK-04");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 5,
                column: "UnitCode",
                value: "SK-05");

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "MaximumGuests", "MinimumGuests", "RoomCount", "UnitCode" },
                values: new object[] { 12, 8, 2, "TK1A-1B" });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "MaximumGuests", "MinimumGuests", "RoomCount", "UnitCode" },
                values: new object[] { 12, 8, 2, "TK2A-2B" });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "MaximumGuests", "MinimumGuests" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "AccommodationUnits",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "MaximumGuests", "MinimumGuests" },
                values: new object[] { null, null });
        }
    }
}
