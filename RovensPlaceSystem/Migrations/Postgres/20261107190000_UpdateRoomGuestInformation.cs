using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations.Postgres;

public partial class UpdateRoomGuestInformation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "AssistantKnowledgeEntries"
            SET "Answer" = 'The resort provides a shared kitchen for guests, especially those staying in Single Fan and Twin Fan Kubos. It has a charcoal stove and barbecue grills; charcoal is sold separately. Please confirm kitchen access for a specific tent or room booking with staff. Guests in Single Fan and Twin Fan Kubos and tent campers share the restroom block, which has seven toilets, and the outdoor beach showers. The Air-Conditioned Room includes a private kitchen with a refrigerator, rice cooker, electric kettle, and cooking and dining wares. The Air-Conditioned Room and Kubo Deluxe each have a private bathroom.',
                "UpdatedAtUtc" = TIMESTAMPTZ '2026-11-07 00:00:00+00'
            WHERE "Id" = -14;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "AssistantKnowledgeEntries"
            SET "Answer" = 'The resort provides a shared kitchen for guests, especially those staying in Single Fan and Twin Fan Kubos. It has a charcoal stove and barbecue grills; charcoal is sold separately. Please confirm kitchen access for a specific tent or room booking with staff. Guests in Single Fan and Twin Fan Kubos and tent campers share the restroom block, which has seven toilets, and the outdoor beach showers. The Airconditioned Studio Type Room (Casa) includes a private kitchen with a refrigerator, rice cooker, electric kettle, and cooking and dining wares. The Casa and Kubo Deluxe each have a private bathroom.',
                "UpdatedAtUtc" = TIMESTAMPTZ '2026-10-22 00:00:00+00'
            WHERE "Id" = -14;
            """);
    }
}
