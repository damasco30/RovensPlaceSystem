using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationRoomMoves : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReservationRoomMoves",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AdditionalCharge = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ChangedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    GuestRequested = table.Column<bool>(type: "INTEGER", nullable: false),
                    PreviousRoom = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    ReplacementRoom = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    ReservationId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservationRoomMoves", roomMove => roomMove.Id);
                    table.ForeignKey(
                        name: "FK_ReservationRoomMoves_Reservations_ReservationId",
                        column: roomMove => roomMove.ReservationId,
                        principalTable: "Reservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationRoomMoves_ReservationId",
                table: "ReservationRoomMoves",
                column: "ReservationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ReservationRoomMoves");
        }
    }
}
