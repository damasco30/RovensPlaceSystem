using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class InitialDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccommodationTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccommodationTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ResortClosures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PublicNotice = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResortClosures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccommodationUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AccommodationTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitCode = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    RoomCount = table.Column<int>(type: "INTEGER", nullable: false),
                    MinimumGuests = table.Column<int>(type: "INTEGER", nullable: true),
                    MaximumGuests = table.Column<int>(type: "INTEGER", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccommodationUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccommodationUnits_AccommodationTypes_AccommodationTypeId",
                        column: x => x.AccommodationTypeId,
                        principalTable: "AccommodationTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PriceRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AccommodationTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                    MinimumGuests = table.Column<int>(type: "INTEGER", nullable: true),
                    MaximumGuests = table.Column<int>(type: "INTEGER", nullable: true),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    RateBasis = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Period = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceRules_AccommodationTypes_AccommodationTypeId",
                        column: x => x.AccommodationTypeId,
                        principalTable: "AccommodationTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GuestName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ContactNumber = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    AlternateContact = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    CheckInDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    CheckOutDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    GuestCount = table.Column<int>(type: "INTEGER", nullable: false),
                    AccommodationTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                    AccommodationUnitId = table.Column<int>(type: "INTEGER", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SpecialRequests = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reservations_AccommodationTypes_AccommodationTypeId",
                        column: x => x.AccommodationTypeId,
                        principalTable: "AccommodationTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_AccommodationUnits_AccommodationUnitId",
                        column: x => x.AccommodationUnitId,
                        principalTable: "AccommodationUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AccommodationTypes",
                columns: new[] { "Id", "Description", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, "Fan-cooled single-room kubo.", true, "Single Fan Kubo" },
                    { 2, "Two-room fan-cooled kubo.", true, "Twin Fan Kubo" },
                    { 3, "Air-conditioned guest room.", true, "Air-Conditioned Room" },
                    { 4, "Large native-style cottage.", true, "Large Native-Style Cottage" },
                    { 5, "Open cottage for day use.", true, "Open Cottage - Day Use" },
                    { 6, "Tent camping area; exact assigned spaces need confirmation.", true, "Tent Camping" }
                });

            migrationBuilder.InsertData(
                table: "AccommodationUnits",
                columns: new[] { "Id", "AccommodationTypeId", "IsActive", "MaximumGuests", "MinimumGuests", "RoomCount", "UnitCode" },
                values: new object[,]
                {
                    { 1, 1, true, 6, 1, 1, "SK-01" },
                    { 2, 1, true, 6, 1, 1, "SK-02" },
                    { 3, 1, true, 6, 1, 1, "SK-03" },
                    { 4, 1, true, 6, 1, 1, "SK-04" },
                    { 5, 1, true, 6, 1, 1, "SK-05" },
                    { 6, 2, true, 12, 8, 2, "TK1A-1B" },
                    { 7, 2, true, 12, 8, 2, "TK2A-2B" },
                    { 8, 3, true, null, null, 1, "AC-01" },
                    { 9, 3, true, null, null, 1, "AC-02" }
                });

            migrationBuilder.InsertData(
                table: "PriceRules",
                columns: new[] { "Id", "AccommodationTypeId", "Amount", "IsActive", "MaximumGuests", "MinimumGuests", "Period", "RateBasis" },
                values: new object[,]
                {
                    { 1, 1, 1500m, true, 3, 2, "PerDay", "GuestTier" },
                    { 2, 1, 2000m, true, 4, 4, "PerDay", "GuestTier" },
                    { 3, 1, 2500m, true, 6, 5, "PerDay", "GuestTier" },
                    { 4, 2, 3500m, true, null, null, null, "Flat" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccommodationTypes_Name",
                table: "AccommodationTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccommodationUnits_AccommodationTypeId",
                table: "AccommodationUnits",
                column: "AccommodationTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_AccommodationUnits_UnitCode",
                table: "AccommodationUnits",
                column: "UnitCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceRules_AccommodationTypeId",
                table: "PriceRules",
                column: "AccommodationTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_AccommodationTypeId",
                table: "Reservations",
                column: "AccommodationTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_AccommodationUnitId",
                table: "Reservations",
                column: "AccommodationUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_CheckInDate_CheckOutDate_Status",
                table: "Reservations",
                columns: new[] { "CheckInDate", "CheckOutDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ResortClosures_StartDate_EndDate",
                table: "ResortClosures",
                columns: new[] { "StartDate", "EndDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PriceRules");

            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "ResortClosures");

            migrationBuilder.DropTable(
                name: "AccommodationUnits");

            migrationBuilder.DropTable(
                name: "AccommodationTypes");
        }
    }
}
