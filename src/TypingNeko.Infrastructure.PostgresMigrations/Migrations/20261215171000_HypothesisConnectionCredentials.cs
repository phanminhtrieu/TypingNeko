using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Infrastructure.Persistence;

#nullable disable

namespace TypingNeko.Infrastructure.PostgresMigrations.Migrations;

[DbContext(typeof(TypingNekoDbContext))]
[Migration("20261215171000_HypothesisConnectionCredentials")]
public partial class HypothesisConnectionCredentials : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ConnectedAtUtc",
            table: "HypothesisConnections",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ProtectedApiToken",
            table: "HypothesisConnections",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "UpdatedAtUtc",
            table: "HypothesisConnections",
            type: "timestamp with time zone",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ConnectedAtUtc", table: "HypothesisConnections");
        migrationBuilder.DropColumn(name: "ProtectedApiToken", table: "HypothesisConnections");
        migrationBuilder.DropColumn(name: "UpdatedAtUtc", table: "HypothesisConnections");
    }
}
