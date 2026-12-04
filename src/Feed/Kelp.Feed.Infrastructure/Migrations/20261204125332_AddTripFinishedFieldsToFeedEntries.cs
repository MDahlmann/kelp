using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kelp.Feed.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTripFinishedFieldsToFeedEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CatchCount",
                table: "FeedEntries",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FinishedAt",
                table: "FeedEntries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "FeedEntries",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CatchCount",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "FinishedAt",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "FeedEntries");
        }
    }
}
