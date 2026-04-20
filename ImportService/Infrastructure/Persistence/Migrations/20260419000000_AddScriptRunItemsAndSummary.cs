using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImportService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScriptRunItemsAndSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── import_script_runs: add summary and items_cleared_at columns ────
            migrationBuilder.AddColumn<string>(
                name: "summary",
                table: "import_script_runs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "items_cleared_at",
                table: "import_script_runs",
                type: "timestamp with time zone",
                nullable: true);

            // ── import_script_run_items table ─────────────────────────────────
            migrationBuilder.CreateTable(
                name: "import_script_run_items",
                columns: table => new
                {
                    id            = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id        = table.Column<Guid>(type: "uuid", nullable: false),
                    step_index    = table.Column<int>(type: "integer", nullable: false),
                    external_id   = table.Column<string>(type: "text", nullable: true),
                    succeeded     = table.Column<bool>(type: "boolean", nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    occurred_at   = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_script_run_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_import_script_run_items_import_script_runs_run_id",
                        column: x => x.run_id,
                        principalTable: "import_script_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_import_script_run_items_run_id_succeeded_occurred_at",
                table: "import_script_run_items",
                columns: new[] { "run_id", "succeeded", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_import_script_run_items_run_id_step_index",
                table: "import_script_run_items",
                columns: new[] { "run_id", "step_index" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "import_script_run_items");

            migrationBuilder.DropColumn(name: "summary",          table: "import_script_runs");
            migrationBuilder.DropColumn(name: "items_cleared_at", table: "import_script_runs");
        }
    }
}
