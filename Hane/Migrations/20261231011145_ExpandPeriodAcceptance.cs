using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hane.Migrations;

/// <inheritdoc />
public partial class _20261231011145_ExpandPeriodAcceptance : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Period",
            table: "Hashings",
            type: "INTEGER",
            nullable: false,
            defaultValue: 30);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Period",
            table: "Hashings");
    }
}
