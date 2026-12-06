using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kelp.Feed.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConditionsToFeedEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConditionsObservedAt",
                table: "FeedEntries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ConditionsTemperatureC",
                table: "FeedEntries",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionsWeatherCode",
                table: "FeedEntries",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionsWindDirectionDeg",
                table: "FeedEntries",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ConditionsWindSpeedMs",
                table: "FeedEntries",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConditionsObservedAt",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "ConditionsTemperatureC",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "ConditionsWeatherCode",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "ConditionsWindDirectionDeg",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "ConditionsWindSpeedMs",
                table: "FeedEntries");
        }
    }
}
