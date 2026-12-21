using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TypingNeko.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyPracticeTagSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DailyPracticeAssignments_LearnerId_GroupId_PracticeDate",
                table: "DailyPracticeAssignments");

            migrationBuilder.AddColumn<string>(
                name: "SelectedTagsJson",
                table: "DailyPracticeAssignments",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "TagSelectionKey",
                table: "DailyPracticeAssignments",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "legacy");

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignments_LearnerId_GroupId_PracticeDate_TagSelectionKey",
                table: "DailyPracticeAssignments",
                columns: new[] { "LearnerId", "GroupId", "PracticeDate", "TagSelectionKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DailyPracticeAssignments_LearnerId_GroupId_PracticeDate_TagSelectionKey",
                table: "DailyPracticeAssignments");

            migrationBuilder.DropColumn(
                name: "SelectedTagsJson",
                table: "DailyPracticeAssignments");

            migrationBuilder.DropColumn(
                name: "TagSelectionKey",
                table: "DailyPracticeAssignments");

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignments_LearnerId_GroupId_PracticeDate",
                table: "DailyPracticeAssignments",
                columns: new[] { "LearnerId", "GroupId", "PracticeDate" },
                unique: true);
        }
    }
}
