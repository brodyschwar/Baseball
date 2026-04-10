using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SeasonService.Infrastructure.Persistence.Migrations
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
                name: "seasons",
                columns: table => new
                {
                    league_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seasons", x => new { x.league_id, x.year });
                });

            migrationBuilder.CreateTable(
                name: "scheduled_games",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    league_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    home_team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    away_team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stadium_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scheduled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    game_type = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scheduled_games", x => x.id);
                    table.ForeignKey(
                        name: "FK_scheduled_games_seasons_league_id_year",
                        columns: x => new { x.league_id, x.year },
                        principalTable: "seasons",
                        principalColumns: new[] { "league_id", "year" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "team_seasons",
                columns: table => new
                {
                    team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    league_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    division_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conference_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_team_seasons", x => new { x.team_id, x.league_id, x.year });
                    table.ForeignKey(
                        name: "FK_team_seasons_seasons_league_id_year",
                        columns: x => new { x.league_id, x.year },
                        principalTable: "seasons",
                        principalColumns: new[] { "league_id", "year" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages",
                columns: new[] { "processed_at", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_scheduled_games_away_team",
                table: "scheduled_games",
                columns: new[] { "away_team_id", "league_id", "year" });

            // Plain index on (league_id, year, scheduled_at). GetGamesOnDate queries
            // filter with a range (>= date, < date+1 day) which this index covers.
            // A functional (scheduled_at::date) expression index is not possible here
            // because timestamptz::date is STABLE (timezone-dependent), not IMMUTABLE,
            // and PostgreSQL rejects STABLE functions in index expressions (42P17).
            migrationBuilder.CreateIndex(
                name: "ix_scheduled_games_date",
                table: "scheduled_games",
                columns: new[] { "league_id", "year", "scheduled_at" });

            migrationBuilder.CreateIndex(
                name: "ix_scheduled_games_home_team",
                table: "scheduled_games",
                columns: new[] { "home_team_id", "league_id", "year" });

            migrationBuilder.CreateIndex(
                name: "ix_scheduled_games_season",
                table: "scheduled_games",
                columns: new[] { "league_id", "year", "game_type", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_scheduled_games_stadium",
                table: "scheduled_games",
                column: "stadium_id");

            migrationBuilder.CreateIndex(
                name: "IX_team_seasons_league_id_year",
                table: "team_seasons",
                columns: new[] { "league_id", "year" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "scheduled_games");

            migrationBuilder.DropTable(
                name: "team_seasons");

            migrationBuilder.DropTable(
                name: "seasons");
        }
    }
}
