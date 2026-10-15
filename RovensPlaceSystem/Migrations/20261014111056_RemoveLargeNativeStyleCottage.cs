using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLargeNativeStyleCottage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AccommodationTypes",
                keyColumn: "Id",
                keyValue: 4);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AccommodationTypes",
                columns: new[] { "Id", "Description", "IsActive", "Name" },
                values: new object[] { 4, "Large native-style cottage.", true, "Large Native-Style Cottage" });
        }
    }
}
