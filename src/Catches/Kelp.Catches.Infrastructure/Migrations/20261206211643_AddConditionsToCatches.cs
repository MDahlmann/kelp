using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kelp.Catches.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConditionsToCatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConditionsObservedAt",
                table: "Catches",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ConditionsTemperatureC",
                table: "Catches",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionsWeatherCode",
                table: "Catches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionsWindDirectionDeg",
                table: "Catches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ConditionsWindSpeedMs",
                table: "Catches",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConditionsObservedAt",
                table: "Catches");

            migrationBuilder.DropColumn(
                name: "ConditionsTemperatureC",
                table: "Catches");

            migrationBuilder.DropColumn(
                name: "ConditionsWeatherCode",
                table: "Catches");

            migrationBuilder.DropColumn(
                name: "ConditionsWindDirectionDeg",
                table: "Catches");

            migrationBuilder.DropColumn(
                name: "ConditionsWindSpeedMs",
                table: "Catches");
        }
    }
}
