using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddLocalSightseeingKnowledge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AssistantKnowledgeEntries",
                columns: new[] { "Id", "Answer", "Question", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { -11, "Cabongaoan Beach in Burgos is known for a natural coastal rock pool popularly called the Death Pool, sometimes called the Depth Pool. Waves and tides can make the area dangerous, so do not assume it is safe for swimming. Ask local staff about current conditions and follow posted warnings.", "What is the Death Pool at Cabongaoan Beach?", new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -10, "The official Province of Pangasinan lists Cabongaoan White Sand Beach, Pao Beach, Paratek Beach, Rolling Hills, and Sangbay Falls among Burgos' natural attractions. These are sightseeing suggestions, not resort recommendations. Please ask resort staff to confirm current access, directions, fees, and conditions before visiting.", "What local sightseeing spots can I visit in Burgos, Pangasinan?", new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -11);

            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -10);
        }
    }
}
