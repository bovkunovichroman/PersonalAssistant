using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TaskPlanner.Api.Data;

#nullable disable

namespace TaskPlanner.Api.Data.Migrations;

[DbContext(typeof(PlannerDbContext))]
[Migration("20260822000000_AddTelegramNotifications")]
public partial class AddTelegramNotifications : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TelegramBotToken",
            table: "UserSettings",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TelegramBotUsername",
            table: "UserSettings",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TelegramChatId",
            table: "UserSettings",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "TelegramNotificationsEnabled",
            table: "UserSettings",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int[]>(
            name: "TelegramReminderOffsetsMinutes",
            table: "UserSettings",
            type: "integer[]",
            nullable: false,
            defaultValueSql: "ARRAY[15,30,5,0]::integer[]");

        migrationBuilder.AddColumn<string>(
            name: "TelegramLinkCode",
            table: "UserSettings",
            type: "character varying(10)",
            maxLength: 10,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "TelegramLinkCodeExpiresAt",
            table: "UserSettings",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TelegramLastUpdateId",
            table: "UserSettings",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "TaskReminders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TaskId = table.Column<Guid>(type: "uuid", nullable: false),
                OffsetMinutes = table.Column<int>(type: "integer", nullable: false),
                SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TaskReminders", x => x.Id);
                table.ForeignKey(
                    name: "FK_TaskReminders_Tasks_TaskId",
                    column: x => x.TaskId,
                    principalTable: "Tasks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TaskReminders_TaskId_OffsetMinutes",
            table: "TaskReminders",
            columns: new[] { "TaskId", "OffsetMinutes" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "TaskReminders");

        migrationBuilder.DropColumn(name: "TelegramBotToken", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramBotUsername", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramChatId", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramNotificationsEnabled", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramReminderOffsetsMinutes", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramLinkCode", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramLinkCodeExpiresAt", table: "UserSettings");
        migrationBuilder.DropColumn(name: "TelegramLastUpdateId", table: "UserSettings");
    }
}
