using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RovensPlaceSystem.Migrations
{
    public partial class AddApprovalEmailAndAccountRecovery : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>("ApprovalEmailStartedAtUtc", "Reservations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<int>("ApprovalEmailStatus", "Reservations", type: "INTEGER", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateTime>("PasswordResetRequestedAtUtc", "ResortAccounts", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>("RecoveryEmail", "ResortAccounts", type: "TEXT", maxLength: 254, nullable: true);
            migrationBuilder.AddColumn<DateTime>("RecoveryEmailRequestedAtUtc", "ResortAccounts", type: "TEXT", nullable: true);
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
