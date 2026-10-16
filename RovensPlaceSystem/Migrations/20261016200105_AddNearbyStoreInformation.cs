using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddNearbyStoreInformation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AssistantKnowledgeEntries",
                columns: new[] { "Id", "Answer", "Question", "UpdatedAtUtc" },
                values: new object[] { -12, "There are nearby local sari-sari stores where guests can buy snacks and basic everyday items. Please ask resort staff for the nearest store and what is available today. We do not have confirmed information about whether the resort prepares meals, so please check with staff before relying on the resort for food.", "Where can I buy food, snacks, or basic amenities near the resort?", new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -12);
        }
    }
}
