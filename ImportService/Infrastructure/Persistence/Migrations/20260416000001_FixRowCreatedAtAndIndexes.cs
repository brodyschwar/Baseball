using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImportService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixRowCreatedAtAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // CR-005: add missing created_at column to import_rows.
            // Backfill existing rows with the current timestamp.
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "import_rows",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            // CR-005: replace old (status, priority) index with (status, priority, created_at)
            // to support deterministic ordering in the polling worker.
            migrationBuilder.DropIndex(
                name: "ix_import_rows_status_priority",
                table: "import_rows");

            migrationBuilder.CreateIndex(
                name: "ix_import_rows_status_priority_created_at",
                table: "import_rows",
                columns: new[] { "status", "priority", "created_at" });

            // CR-013: recreate (script_id, created_at) index with DESC on created_at
            // for efficient newest-first listing of runs per script.
            migrationBuilder.DropIndex(
                name: "ix_import_script_runs_script_id_created_at",
                table: "import_script_runs");

            migrationBuilder.CreateIndex(
                name: "ix_import_script_runs_script_id_created_at",
                table: "import_script_runs",
                columns: new[] { "script_id", "created_at" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_import_script_runs_script_id_created_at",
                table: "import_script_runs");

            migrationBuilder.CreateIndex(
                name: "ix_import_script_runs_script_id_created_at",
                table: "import_script_runs",
                columns: new[] { "script_id", "created_at" });

            migrationBuilder.DropIndex(
                name: "ix_import_rows_status_priority_created_at",
                table: "import_rows");

            migrationBuilder.CreateIndex(
                name: "ix_import_rows_status_priority",
                table: "import_rows",
                columns: new[] { "status", "priority" });

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "import_rows");
        }
    }
}
