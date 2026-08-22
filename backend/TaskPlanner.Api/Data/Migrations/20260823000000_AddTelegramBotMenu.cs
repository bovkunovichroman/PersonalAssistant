using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TaskPlanner.Api.Data;

#nullable disable

namespace TaskPlanner.Api.Data.Migrations;

[DbContext(typeof(PlannerDbContext))]
[Migration("20260823000000_AddTelegramBotMenu")]
public partial class AddTelegramBotMenu : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TimeZoneId",
            table: "UserSettings",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "UTC");

        migrationBuilder.AddColumn<string>(
            name: "TelegramPendingAction",
            table: "UserSettings",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "TelegramPendingTaskId",
            table: "UserSettings",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TelegramLastSearch",
            table: "UserSettings",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "TimeZoneId", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramPendingAction", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramPendingTaskId", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramLastSearch", table: "UserSettings");
    }
}
