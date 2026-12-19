using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TypingNeko.Infrastructure.PostgresMigrations.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyPracticeTargetIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DailyPracticeAssignmentWords_AssignmentId_VocabularyEntryId",
                table: "DailyPracticeAssignmentWords");

            migrationBuilder.AddColumn<Guid>(
                name: "DailyPracticeAssignmentWordId",
                table: "PracticeAttempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAtUtc",
                table: "HypothesisAnnotations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "VocabularyEntryId",
                table: "DailyPracticeAssignmentWords",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "SourceAnnotationId",
                table: "DailyPracticeAssignmentWords",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "DailyPracticeAssignments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE \"PracticeSessions\" SET \"DailyPracticeAssignmentId\" = NULL WHERE \"DailyPracticeAssignmentId\" IS NOT NULL;");
            migrationBuilder.Sql("DELETE FROM \"DailyPracticeAssignmentWords\";");
            migrationBuilder.Sql("DELETE FROM \"DailyPracticeAssignments\";");

            migrationBuilder.CreateIndex(
                name: "IX_PracticeAttempts_DailyPracticeAssignmentWordId",
                table: "PracticeAttempts",
                column: "DailyPracticeAssignmentWordId");

            migrationBuilder.CreateIndex(
                name: "IX_HypothesisAnnotations_LearnerId_GroupId_CreatedAtUtc",
                table: "HypothesisAnnotations",
                columns: new[] { "LearnerId", "GroupId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignmentWords_AssignmentId_SourceAnnotationId",
                table: "DailyPracticeAssignmentWords",
                columns: new[] { "AssignmentId", "SourceAnnotationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PracticeAttempts_DailyPracticeAssignmentWordId",
                table: "PracticeAttempts");

            migrationBuilder.DropIndex(
                name: "IX_HypothesisAnnotations_LearnerId_GroupId_CreatedAtUtc",
                table: "HypothesisAnnotations");

            migrationBuilder.DropIndex(
                name: "IX_DailyPracticeAssignmentWords_AssignmentId_SourceAnnotationId",
                table: "DailyPracticeAssignmentWords");

            migrationBuilder.DropColumn(
                name: "DailyPracticeAssignmentWordId",
                table: "PracticeAttempts");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "SourceAnnotationId",
                table: "DailyPracticeAssignmentWords");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "DailyPracticeAssignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "VocabularyEntryId",
                table: "DailyPracticeAssignmentWords",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyPracticeAssignmentWords_AssignmentId_VocabularyEntryId",
                table: "DailyPracticeAssignmentWords",
                columns: new[] { "AssignmentId", "VocabularyEntryId" },
                unique: true);
        }
    }
}
