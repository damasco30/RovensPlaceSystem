using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RovensPlaceSystem.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccommodationTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccommodationTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssistantKnowledgeEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Question = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Answer = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantKnowledgeEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ResortAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedUsername = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SecurityStamp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResortAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ResortClosures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PublicNotice = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResortClosures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccommodationUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccommodationTypeId = table.Column<int>(type: "integer", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RoomCount = table.Column<int>(type: "integer", nullable: false),
                    MinimumGuests = table.Column<int>(type: "integer", nullable: true),
                    MaximumGuests = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccommodationTypeId = table.Column<int>(type: "integer", nullable: false),
                    MinimumGuests = table.Column<int>(type: "integer", nullable: true),
                    MaximumGuests = table.Column<int>(type: "integer", nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    RateBasis = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Period = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GuestName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ContactNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AlternateContact = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CheckInDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CheckOutDate = table.Column<DateOnly>(type: "date", nullable: false),
                    GuestCount = table.Column<int>(type: "integer", nullable: false),
                    AccommodationTypeId = table.Column<int>(type: "integer", nullable: false),
                    AccommodationUnitId = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    SpecialRequests = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                    { 5, "Open cottage for day use.", true, "Open Cottage - Day Use" },
                    { 6, "Tent camping area; exact assigned spaces need confirmation.", true, "Tent Camping" }
                });

            migrationBuilder.InsertData(
                table: "AssistantKnowledgeEntries",
                columns: new[] { "Id", "Answer", "Question", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { -12, "There are nearby local sari-sari stores where guests can buy snacks and basic everyday items. Please ask resort staff for the nearest store and what is available today. We do not have confirmed information about whether the resort prepares meals, so please check with staff before relying on the resort for food.", "Where can I buy food, snacks, or basic amenities near the resort?", new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -11, "Cabongaoan Beach in Burgos is known for a natural coastal rock pool popularly called the Death Pool, sometimes called the Depth Pool. Waves and tides can make the area dangerous, so do not assume it is safe for swimming. Ask local staff about current conditions and follow posted warnings.", "What is the Death Pool at Cabongaoan Beach?", new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -10, "The official Province of Pangasinan lists Cabongaoan White Sand Beach, Pao Beach, Paratek Beach, Rolling Hills, and Sangbay Falls among Burgos' natural attractions. These are sightseeing suggestions, not resort recommendations. Please ask resort staff to confirm current access, directions, fees, and conditions before visiting.", "What local sightseeing spots can I visit in Burgos, Pangasinan?", new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc) }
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
                name: "IX_AssistantKnowledgeEntries_UpdatedAtUtc",
                table: "AssistantKnowledgeEntries",
                column: "UpdatedAtUtc");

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
                name: "IX_ResortAccounts_NormalizedUsername",
                table: "ResortAccounts",
                column: "NormalizedUsername",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResortAccounts_Role",
                table: "ResortAccounts",
                column: "Role");

            migrationBuilder.CreateIndex(
                name: "IX_ResortClosures_StartDate_EndDate",
                table: "ResortClosures",
                columns: new[] { "StartDate", "EndDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssistantKnowledgeEntries");

            migrationBuilder.DropTable(
                name: "PriceRules");

            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "ResortAccounts");

            migrationBuilder.DropTable(
                name: "ResortClosures");

            migrationBuilder.DropTable(
                name: "AccommodationUnits");

            migrationBuilder.DropTable(
                name: "AccommodationTypes");
        }
    }
}
