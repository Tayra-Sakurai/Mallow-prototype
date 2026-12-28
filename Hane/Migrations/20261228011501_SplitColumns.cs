using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hane.Migrations;

/// <inheritdoc />
public partial class _20261228011501_SplitColumns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            @"
ALTER TABLE ""Hashings"" ADD COLUMN ""IssuerFromLabel"" TEXT NOT NULL DEFAULT '';

UPDATE ""Hashings""
SET
    ""IssuerFromLabel"" = CASE
        WHEN INSTR(""Name"", ':') > 0 THEN SUBSTR(""Name"", 1, INSTR(""Name"", ':') - 1)
        ELSE ''
    END,

    ""Name"" = CASE
        WHEN INSTR(""Name"", ':') > 0 THEN SUBSTR(""Name"", INSTR(""Name"", ':') + 1)
        ELSE ""Name""
    END;
            ");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IssuerFromLabel",
            table: "Hashings");
    }
}
