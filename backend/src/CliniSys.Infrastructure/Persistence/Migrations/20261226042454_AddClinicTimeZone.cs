using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CliniSys.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicTimeZone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "ClinicSettings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "America/Sao_Paulo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "ClinicSettings");
        }
    }
}
