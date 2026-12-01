using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kelp.Feed.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeedEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AnglerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TripId = table.Column<Guid>(type: "uuid", nullable: false),
                    CatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    SpotName = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedEntries_Kind_TripId_CatchId",
                table: "FeedEntries",
                columns: new[] { "Kind", "TripId", "CatchId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_FeedEntries_OccurredAt",
                table: "FeedEntries",
                column: "OccurredAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeedEntries");
        }
    }
}
