using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlayerService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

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
                name: "players",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    middle_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    last_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    suffix = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: false),
                    birth_city = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    birth_region = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    birth_country = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    height_inches = table.Column<int>(type: "integer", nullable: true),
                    batting_handedness = table.Column<int>(type: "integer", nullable: false),
                    throwing_handedness = table.Column<int>(type: "integer", nullable: false),
                    debut_date = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_players", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "player_aliases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    value = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    normalized_value = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    source = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_aliases", x => x.id);
                    table.ForeignKey(
                        name: "FK_player_aliases_players_player_id",
                        column: x => x.player_id,
                        principalTable: "players",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "player_external_ids",
                columns: table => new
                {
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false),
                    value = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_external_ids", x => new { x.player_id, x.source });
                    table.ForeignKey(
                        name: "FK_player_external_ids_players_player_id",
                        column: x => x.player_id,
                        principalTable: "players",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "player_status_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_status_periods", x => x.id);
                    table.ForeignKey(
                        name: "FK_player_status_periods_players_player_id",
                        column: x => x.player_id,
                        principalTable: "players",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages",
                columns: new[] { "processed_at", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ux_player_aliases_player_normalized",
                table: "player_aliases",
                columns: new[] { "player_id", "normalized_value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_player_external_ids_source_value",
                table: "player_external_ids",
                columns: new[] { "source", "value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_player_status_periods_player_effective_from",
                table: "player_status_periods",
                columns: new[] { "player_id", "effective_from" });

            migrationBuilder.CreateIndex(
                name: "ix_players_date_of_birth",
                table: "players",
                column: "date_of_birth");

            // GIN trigram index for fuzzy name resolution (ResolvePlayerByName).
            // EF Core cannot express the gin_trgm_ops opclass, so this is raw SQL.
            // The pg_trgm extension is enabled above via the model annotation.
            migrationBuilder.Sql(
                "CREATE INDEX ix_player_aliases_normalized_value_trgm " +
                "ON player_aliases USING GIN (normalized_value gin_trgm_ops);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_player_aliases_normalized_value_trgm;");

            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "player_aliases");

            migrationBuilder.DropTable(
                name: "player_external_ids");

            migrationBuilder.DropTable(
                name: "player_status_periods");

            migrationBuilder.DropTable(
                name: "players");
        }
    }
}
