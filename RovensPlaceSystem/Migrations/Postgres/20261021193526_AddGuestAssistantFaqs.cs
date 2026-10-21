using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RovensPlaceSystem.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class AddGuestAssistantFaqs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -12,
                columns: new[] { "Answer", "UpdatedAtUtc" },
                values: new object[]
                {
                    "Guests can buy fresh ingredients and supplies at Burgos Public Market before traveling to the beach. Nearby sari-sari stores and the resort's small shop may have basic items. The resort shop has limited essentials such as drinking water, ice, charcoal, beer, and basic condiments; availability can vary. Ask resort staff what is available today. Guests should bring the food and ingredients they plan to cook.",
                    new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc)
                });

            migrationBuilder.UpdateData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -10,
                columns: new[] { "Answer", "Question", "UpdatedAtUtc" },
                values: new object[]
                {
                    "Local sights around Burgos include Cabongaoan White Sand Beach, Pao Beach, Paratek Beach, Rolling Hills, and Sangbay Falls. Cabongaoan Beach is known for its pale sand and clear water. The Death/Depth Pool is among the coastal rock formations; reaching it involves a walk over sharp, uneven rocks, so wear sturdy footwear. Pao Beach is another coastal option, and visitors may encounter rock formations around Paratek Beach. Ask resort staff to confirm current access, directions, fees, and conditions for all sights before setting out. Tides and waves can make the Death/Depth Pool dangerous; ask staff about current conditions and do not enter if conditions are rough or uncertain.",
                    "What local sights can guests visit in Burgos?",
                    new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc)
                });

            migrationBuilder.InsertData(
                table: "AssistantKnowledgeEntries",
                columns: new[] { "Id", "Answer", "Question", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { -18, "The Death/Depth Pool is a deep natural pool beside sharp, uneven rocks. Swimming may be possible when conditions are calm, but it is not always safe. Tide and waves change, so no fixed time guarantees safe swimming. Ask resort staff about current conditions before going in, follow local warnings, and wear aqua shoes. If the water is rough or safety is uncertain, stay out and enjoy the view from shore.", "Is swimming at the Death/Depth Pool allowed or safe? What should guests know?", new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -17, "From the Alaminos City Bus Terminal, ask for a bus bound for Santa Cruz, Zambales, and confirm with the driver or conductor that it passes Burgos Public Market. If available, a local jeepney may also travel that route. Ask to be dropped off at Burgos Public Market, then hire a tricycle to Cabongaoan Beach and Roven's Place. The tricycle ride is about an hour and is often reported at around ₱350 per tricycle for up to three or four passengers. Bus availability, fares, and tricycle prices can change, so confirm them before traveling. Arrange a return pickup with your tricycle driver, since rides may be limited near the beach.", "How can I travel from Alaminos to Roven's Place by public transportation?", new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -16, "Guests can travel to Burgos Public Market and arrange a tricycle to Roven's Place. Please contact resort staff before traveling to confirm the current bus route, tricycle fare and availability, road conditions, and return ride. The standard resort entrance fee is ₱100 per guest, with tent pitching included. Resort hours shared with the project are 8:00 AM–4:00 PM for day use and 4:00 PM–10:00 PM for night use; confirm the current schedule and rules with staff. Quiet hours begin at 10:00 PM. Fees and visiting hours for nearby sights may differ, so confirm them with staff before your trip. The walk to the Death/Depth Pool crosses sharp, uneven rocks; wear sturdy footwear and ask staff about that day's tide and conditions. No fixed time guarantees safe swimming, and night swimming at the pool should not be assumed safe or allowed.", "What should guests know about directions, access, fees, and hours for nearby sights?", new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -15, "The standard resort entrance fee is ₱100 per guest, and pitching your own tent is included after paying the entrance fee. Please contact resort staff to confirm the current rate and arrangements before your visit.", "What is the current rate for tent or camping stays?", new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -14, "The resort provides a shared kitchen for guests, especially those staying in Single Fan and Twin Fan Kubos. It has a charcoal stove and barbecue grills; charcoal is sold separately. Please confirm kitchen access for a specific tent or room booking with staff. Guests in Single Fan and Twin Fan Kubos and tent campers share the restroom block, which has seven toilets, and the outdoor beach showers. The Airconditioned Studio Type Room (Casa) includes a private kitchen with a refrigerator, rice cooker, electric kettle, and cooking and dining wares. The Casa and Kubo Deluxe each have a private bathroom.", "Which cooking and bathroom facilities are available, and are they private or shared?", new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { -13, "Guests should buy and bring their own raw or cooked food and ingredients before arriving. Burgos Public Market is a place to buy fresh produce, meat, seafood, and dry goods on the way to the beach. The resort has a small shop with limited essentials such as drinking water, ice, charcoal, beer, and basic condiments; availability may vary. Guests can use the shared cooking facilities and barbecue grills to prepare meals. Informal paluto help from nearby residents or caretakers may sometimes be available, but it is not an official or guaranteed resort service. Please confirm current options with staff.", "Does the resort prepare or sell food, and where can guests get food?", new DateTime(2026, 10, 22, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -18);

            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -17);

            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -16);

            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -15);

            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -14);

            migrationBuilder.DeleteData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -13);

            migrationBuilder.UpdateData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -12,
                columns: new[] { "Answer", "UpdatedAtUtc" },
                values: new object[]
                {
                    "There are nearby local sari-sari stores where guests can buy snacks and basic everyday items. Please ask resort staff for the nearest store and what is available today. We do not have confirmed information about whether the resort prepares meals, so please check with staff before relying on the resort for food.",
                    new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc)
                });

            migrationBuilder.UpdateData(
                table: "AssistantKnowledgeEntries",
                keyColumn: "Id",
                keyValue: -10,
                columns: new[] { "Answer", "Question", "UpdatedAtUtc" },
                values: new object[]
                {
                    "The official Province of Pangasinan lists Cabongaoan White Sand Beach, Pao Beach, Paratek Beach, Rolling Hills, and Sangbay Falls among Burgos' natural attractions. These are sightseeing suggestions, not resort recommendations. Please ask resort staff to confirm current access, directions, fees, and conditions before visiting.",
                    "What local sightseeing spots can I visit in Burgos, Pangasinan?",
                    new DateTime(2026, 10, 17, 0, 0, 0, 0, DateTimeKind.Utc)
                });
        }
    }
}
