using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CliniSys.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReminderSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ReceivesReminders",
                table: "Patients",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "ClinicSettings",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "ClinicSettings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "ClinicSettings",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ReminderHoursBefore",
                table: "ClinicSettings",
                type: "integer",
                nullable: false,
                defaultValue: 24);

            migrationBuilder.AddColumn<string>(
                name: "ReminderLanguage",
                table: "ClinicSettings",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "pt-BR");

            migrationBuilder.AddColumn<bool>(
                name: "RemindersEnabled",
                table: "ClinicSettings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduledAt",
                table: "Appointments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.Sql("""UPDATE "Appointments" SET "ScheduledAt" = "CreatedAt";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceivesReminders",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "ReminderHoursBefore",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "ReminderLanguage",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "RemindersEnabled",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "ScheduledAt",
                table: "Appointments");
        }
    }
}
