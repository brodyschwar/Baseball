using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StadiumService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    payload = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "stadiums",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    location_city = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    location_state = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    location_country = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    opened_on = table.Column<DateOnly>(type: "date", nullable: false),
                    closed_on = table.Column<DateOnly>(type: "date", nullable: true),
                    type = table.Column<int>(type: "integer", nullable: false),
                    orientation = table.Column<int>(type: "integer", nullable: false),
                    playing_surface = table.Column<int>(type: "integer", nullable: false),
                    elevation = table.Column<int>(type: "integer", nullable: false),
                    capacity = table.Column<int>(type: "integer", nullable: true),
                    dimensions_left_field = table.Column<int>(type: "integer", nullable: true),
                    dimensions_left_center = table.Column<int>(type: "integer", nullable: true),
                    dimensions_center = table.Column<int>(type: "integer", nullable: true),
                    dimensions_right_center = table.Column<int>(type: "integer", nullable: true),
                    dimensions_right_field = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stadiums", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "stadium_external_ids",
                columns: table => new
                {
                    stadium_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false),
                    value = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stadium_external_ids", x => new { x.stadium_id, x.source });
                    table.ForeignKey(
                        name: "FK_stadium_external_ids_stadiums_stadium_id",
                        column: x => x.stadium_id,
                        principalTable: "stadiums",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages",
                columns: new[] { "processed_at", "occurred_at" },
                filter: "processed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_stadium_external_ids_source_value",
                table: "stadium_external_ids",
                columns: new[] { "source", "value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stadiums_active",
                table: "stadiums",
                column: "id",
                filter: "closed_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_stadiums_opened_on",
                table: "stadiums",
                column: "opened_on");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "stadium_external_ids");

            migrationBuilder.DropTable(
                name: "stadiums");
        }
    }
}
