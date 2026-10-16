using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddAssistantKnowledgeEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssistantKnowledgeEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Question = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    Answer = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantKnowledgeEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantKnowledgeEntries_UpdatedAtUtc",
                table: "AssistantKnowledgeEntries",
                column: "UpdatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssistantKnowledgeEntries");
        }
    }
}
