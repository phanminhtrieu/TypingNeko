using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Infrastructure.Persistence;

#nullable disable

namespace TypingNeko.Infrastructure.PostgresMigrations.Migrations;

[DbContext(typeof(TypingNekoDbContext))]
[Migration("20261215170000_GoogleUserIdentity")]
public partial class GoogleUserIdentity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "GoogleEmail",
            table: "Learners",
            type: "character varying(320)",
            maxLength: 320,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "GoogleSubject",
            table: "Learners",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Learners_GoogleSubject",
            table: "Learners",
            column: "GoogleSubject",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Learners_GoogleSubject",
            table: "Learners");

        migrationBuilder.DropColumn(
            name: "GoogleEmail",
            table: "Learners");

        migrationBuilder.DropColumn(
            name: "GoogleSubject",
            table: "Learners");
    }
}
