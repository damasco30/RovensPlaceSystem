using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RovensPlaceSystem.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class AddPricingHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PriceChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PriceRuleId = table.Column<int>(type: "integer", nullable: false),
                    PreviousAmount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    NewAmount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ChangedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceChanges_PriceRules_PriceRuleId",
                        column: x => x.PriceRuleId,
                        principalTable: "PriceRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "PriceRules",
                columns: new[] { "Id", "AccommodationTypeId", "Amount", "IsActive", "MaximumGuests", "MinimumGuests", "Period", "RateBasis" },
                values: new object[,]
                {
                    { 5, 3, 5000m, true, null, null, "PerDay", "Flat" },
                    { 6, 5, 500m, true, null, null, "PerDay", "Flat" },
                    { 7, 6, 100m, true, null, null, null, "PerGuest" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PriceChanges_ChangedAtUtc",
                table: "PriceChanges",
                column: "ChangedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_PriceChanges_PriceRuleId",
                table: "PriceChanges",
                column: "PriceRuleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PriceChanges");

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: 7);
        }
    }
}
