using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hane.Migrations;

/// <inheritdoc />
public partial class _20261225061338_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Hashings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                SecretKeyEncrypted = table.Column<byte[]>(type: "BLOB", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Issuer = table.Column<string>(type: "TEXT", nullable: false),
                Algorithm = table.Column<int>(type: "INTEGER", nullable: false),
                TotpLength = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Hashings", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Hashings");
    }
}
