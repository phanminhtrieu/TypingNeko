using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TypingNeko.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyPracticeAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DailyPracticeAssignmentId",
                table: "PracticeSessions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DailyPracticeAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    LearnerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    GroupId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    PracticeDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPracticeAssignments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailyPracticeAssignmentWords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    VocabularyEntryId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Ordinal = table.Column<int>(type: "INTEGER", nullable: false),
                    DisplayTextSnapshot = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPracticeAssignmentWords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyPracticeAssignmentWords_DailyPracticeAssignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "DailyPracticeAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PracticeSessions_DailyPracticeAssignmentId",
                table: "PracticeSessions",
                column: "DailyPracticeAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignments_LearnerId_GroupId_PracticeDate",
                table: "DailyPracticeAssignments",
                columns: new[] { "LearnerId", "GroupId", "PracticeDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignmentWords_AssignmentId_Ordinal",
                table: "DailyPracticeAssignmentWords",
                columns: new[] { "AssignmentId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignmentWords_AssignmentId_VocabularyEntryId",
                table: "DailyPracticeAssignmentWords",
                columns: new[] { "AssignmentId", "VocabularyEntryId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PracticeSessions_DailyPracticeAssignments_DailyPracticeAssignmentId",
                table: "PracticeSessions",
                column: "DailyPracticeAssignmentId",
                principalTable: "DailyPracticeAssignments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PracticeSessions_DailyPracticeAssignments_DailyPracticeAssignmentId",
                table: "PracticeSessions");

            migrationBuilder.DropTable(
                name: "DailyPracticeAssignmentWords");

            migrationBuilder.DropTable(
                name: "DailyPracticeAssignments");

            migrationBuilder.DropIndex(
                name: "IX_PracticeSessions_DailyPracticeAssignmentId",
                table: "PracticeSessions");

            migrationBuilder.DropColumn(
                name: "DailyPracticeAssignmentId",
                table: "PracticeSessions");
        }
    }
}
