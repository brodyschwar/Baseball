using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SeasonService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixOutboxPendingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Replace the old composite index (processed_at, occurred_at) with a
            // filtered partial index on occurred_at WHERE processed_at IS NULL.
            // The partial index stays bounded to the pending backlog and is the
            // correct shape for the OutboxPoller's polling query.
            migrationBuilder.DropIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages",
                column: "occurred_at",
                filter: "processed_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_pending",
                table: "outbox_messages",
                columns: new[] { "processed_at", "occurred_at" });
        }
    }
}
