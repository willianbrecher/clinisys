using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CliniSys.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientCheckIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArrivedAt",
                table: "Appointments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StatusBeforeVisit",
                table: "Appointments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VisitEndedAt",
                table: "Appointments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VisitStartedAt",
                table: "Appointments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "Appointments",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArrivedAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "StatusBeforeVisit",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "VisitEndedAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "VisitStartedAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "Appointments");
        }
    }
}
