using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kelp.Feed.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCatchFieldsToFeedEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "LengthCm",
                table: "FeedEntries",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Species",
                table: "FeedEntries",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "FeedEntries",
                type: "numeric",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LengthCm",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "Species",
                table: "FeedEntries");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "FeedEntries");
        }
    }
}
