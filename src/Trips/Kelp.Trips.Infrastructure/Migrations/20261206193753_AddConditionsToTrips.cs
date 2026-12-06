using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kelp.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConditionsToTrips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConditionsObservedAt",
                table: "Trips",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ConditionsTemperatureC",
                table: "Trips",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionsWeatherCode",
                table: "Trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionsWindDirectionDeg",
                table: "Trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ConditionsWindSpeedMs",
                table: "Trips",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConditionsObservedAt",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "ConditionsTemperatureC",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "ConditionsWeatherCode",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "ConditionsWindDirectionDeg",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "ConditionsWindSpeedMs",
                table: "Trips");
        }
    }
}
