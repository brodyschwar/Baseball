using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StadiumService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStadiumAttributePeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "capacity",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "dimensions_center",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "dimensions_left_center",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "dimensions_left_field",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "dimensions_right_center",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "dimensions_right_field",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "playing_surface",
                table: "stadiums");

            migrationBuilder.DropColumn(
                name: "type",
                table: "stadiums");

            migrationBuilder.CreateTable(
                name: "stadium_attribute_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    stadium_id = table.Column<Guid>(type: "uuid", nullable: false),
                    playing_surface = table.Column<int>(type: "integer", nullable: false),
                    roof_type = table.Column<int>(type: "integer", nullable: false),
                    capacity = table.Column<int>(type: "integer", nullable: true),
                    dimensions_left_field = table.Column<int>(type: "integer", nullable: true),
                    dimensions_left_center = table.Column<int>(type: "integer", nullable: true),
                    dimensions_center = table.Column<int>(type: "integer", nullable: true),
                    dimensions_right_center = table.Column<int>(type: "integer", nullable: true),
                    dimensions_right_field = table.Column<int>(type: "integer", nullable: true),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stadium_attribute_periods", x => x.id);
                    table.ForeignKey(
                        name: "FK_stadium_attribute_periods_stadiums_stadium_id",
                        column: x => x.stadium_id,
                        principalTable: "stadiums",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stadium_attribute_periods_stadium_effective_from",
                table: "stadium_attribute_periods",
                columns: new[] { "stadium_id", "effective_from" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stadium_attribute_periods");

            migrationBuilder.AddColumn<int>(
                name: "capacity",
                table: "stadiums",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dimensions_center",
                table: "stadiums",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dimensions_left_center",
                table: "stadiums",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dimensions_left_field",
                table: "stadiums",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dimensions_right_center",
                table: "stadiums",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dimensions_right_field",
                table: "stadiums",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "playing_surface",
                table: "stadiums",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "type",
                table: "stadiums",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }
    }
}
