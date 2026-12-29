using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hane.Migrations;

/// <inheritdoc />
public partial class _20261229025707_ClearDatabase : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"DELETE FROM ""Hashings"";");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"DELETE FROM ""Hashings"";");
    }
}
