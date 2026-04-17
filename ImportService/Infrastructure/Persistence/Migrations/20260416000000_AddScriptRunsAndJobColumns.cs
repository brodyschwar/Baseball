using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImportService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScriptRunsAndJobColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── import_jobs: add conflict_mode and failure_mode ────────────────
            migrationBuilder.AddColumn<string>(
                name: "conflict_mode",
                table: "import_jobs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "SkipExisting");

            migrationBuilder.AddColumn<string>(
                name: "failure_mode",
                table: "import_jobs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "ContinueOnError");

            // ── import_rows: add resolved_action ──────────────────────────────
            migrationBuilder.AddColumn<string>(
                name: "resolved_action",
                table: "import_rows",
                type: "jsonb",
                nullable: true);

            // ── import_script_runs table ──────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "import_script_runs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    script_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    script_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    parameters_json = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    conflict_mode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    failure_mode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    total_items = table.Column<int>(type: "integer", nullable: true),
                    processed_items = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    succeeded_items = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    failed_items = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    current_step_index = table.Column<int>(type: "integer", nullable: false, defaultValue: -1),
                    step_results_json = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "[]"),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_script_runs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_import_script_runs_status_created_at",
                table: "import_script_runs",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_import_script_runs_script_id_created_at",
                table: "import_script_runs",
                columns: new[] { "script_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "import_script_runs");

            migrationBuilder.DropColumn(name: "resolved_action", table: "import_rows");
            migrationBuilder.DropColumn(name: "conflict_mode",   table: "import_jobs");
            migrationBuilder.DropColumn(name: "failure_mode",    table: "import_jobs");
        }
    }
}
