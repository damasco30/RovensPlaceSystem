using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations.Postgres
{
    public partial class AddApprovalEmailAndAccountRecovery : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>("ApprovalEmailStartedAtUtc", "Reservations", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<int>("ApprovalEmailStatus", "Reservations", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateTime>("PasswordResetRequestedAtUtc", "ResortAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<string>("RecoveryEmail", "ResortAccounts", type: "character varying(254)", maxLength: 254, nullable: true);
            migrationBuilder.AddColumn<DateTime>("RecoveryEmailRequestedAtUtc", "ResortAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.CreateIndex("IX_Reservations_ApprovalEmailStatus", "Reservations", "ApprovalEmailStatus");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex("IX_Reservations_ApprovalEmailStatus", "Reservations");
            migrationBuilder.DropColumn("ApprovalEmailStartedAtUtc", "Reservations");
            migrationBuilder.DropColumn("ApprovalEmailStatus", "Reservations");
            migrationBuilder.DropColumn("PasswordResetRequestedAtUtc", "ResortAccounts");
            migrationBuilder.DropColumn("RecoveryEmail", "ResortAccounts");
            migrationBuilder.DropColumn("RecoveryEmailRequestedAtUtc", "ResortAccounts");
        }
    }
}
