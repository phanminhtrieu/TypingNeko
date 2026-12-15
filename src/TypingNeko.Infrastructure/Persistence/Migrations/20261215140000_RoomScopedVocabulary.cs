using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Infrastructure.Persistence;

#nullable disable

namespace TypingNeko.Infrastructure.Persistence.Migrations;

[DbContext(typeof(TypingNekoDbContext))]
[Migration("20261215140000_RoomScopedVocabulary")]
public partial class RoomScopedVocabulary : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_VocabularyEntries_LearnerId_NormalizedText",
            table: "VocabularyEntries");

        migrationBuilder.AddColumn<string>(
            name: "GroupId",
            table: "HypothesisAnnotations",
            type: "TEXT",
            maxLength: 200,
            nullable: false,
            defaultValue: "legacy-unassigned");

        migrationBuilder.AddColumn<string>(
            name: "GroupId",
            table: "VocabularyEntries",
            type: "TEXT",
            maxLength: 200,
            nullable: false,
            defaultValue: "legacy-unassigned");

        migrationBuilder.AddColumn<string>(
            name: "GroupId",
            table: "PracticeSessions",
            type: "TEXT",
            maxLength: 200,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "HypothesisRooms",
            columns: table => new
            {
                LearnerId = table.Column<Guid>(type: "TEXT", nullable: false),
                GroupId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                GroupType = table.Column<string>(type: "TEXT", nullable: true),
                IsMember = table.Column<bool>(type: "INTEGER", nullable: false),
                LastMembershipCheckUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                LastSuccessfulSyncUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                LastSyncStatus = table.Column<int>(type: "INTEGER", nullable: false),
                LastSyncMessage = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HypothesisRooms", x => new { x.LearnerId, x.GroupId });
            });

        migrationBuilder.Sql("""
            CREATE TABLE HypothesisConnections_new (
                LearnerId TEXT NOT NULL CONSTRAINT PK_HypothesisConnections PRIMARY KEY,
                HypothesisUserId TEXT NULL,
                IsEnabled INTEGER NOT NULL
            );
            INSERT INTO HypothesisConnections_new (LearnerId, HypothesisUserId, IsEnabled)
            SELECT LearnerId, HypothesisUserId, IsEnabled FROM HypothesisConnections;
            DROP TABLE HypothesisConnections;
            ALTER TABLE HypothesisConnections_new RENAME TO HypothesisConnections;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_VocabularyEntries_LearnerId_GroupId_NormalizedText",
            table: "VocabularyEntries",
            columns: new[] { "LearnerId", "GroupId", "NormalizedText" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_VocabularyEntries_LearnerId_GroupId_NormalizedText",
            table: "VocabularyEntries");

        migrationBuilder.Sql("""
            CREATE TABLE HypothesisConnections_new (
                LearnerId TEXT NOT NULL CONSTRAINT PK_HypothesisConnections PRIMARY KEY,
                HypothesisUserId TEXT NULL,
                IsEnabled INTEGER NOT NULL,
                LastSuccessfulSyncUtc TEXT NULL,
                LastSyncStatus INTEGER NOT NULL DEFAULT 0
            );
            INSERT INTO HypothesisConnections_new (LearnerId, HypothesisUserId, IsEnabled)
            SELECT LearnerId, HypothesisUserId, IsEnabled FROM HypothesisConnections;
            DROP TABLE HypothesisConnections;
            ALTER TABLE HypothesisConnections_new RENAME TO HypothesisConnections;
            """);

        migrationBuilder.DropTable(name: "HypothesisRooms");
        migrationBuilder.Sql("""
            CREATE TABLE HypothesisAnnotations_old (
                Id TEXT NOT NULL CONSTRAINT PK_HypothesisAnnotations PRIMARY KEY,
                LearnerId TEXT NOT NULL,
                Uri TEXT NOT NULL,
                HighlightText TEXT NOT NULL,
                TagsJson TEXT NOT NULL,
                UpdatedAtUtc TEXT NOT NULL,
                LastObservedAtUtc TEXT NOT NULL
            );
            INSERT INTO HypothesisAnnotations_old (Id, LearnerId, Uri, HighlightText, TagsJson, UpdatedAtUtc, LastObservedAtUtc)
            SELECT Id, LearnerId, Uri, HighlightText, TagsJson, UpdatedAtUtc, LastObservedAtUtc FROM HypothesisAnnotations;
            DROP TABLE HypothesisAnnotations;
            ALTER TABLE HypothesisAnnotations_old RENAME TO HypothesisAnnotations;

            CREATE TABLE VocabularyEntries_old (
                Id TEXT NOT NULL CONSTRAINT PK_VocabularyEntries PRIMARY KEY,
                LearnerId TEXT NOT NULL,
                DisplayText TEXT NOT NULL,
                NormalizedText TEXT NOT NULL,
                IsActive INTEGER NOT NULL,
                IsPhraseConfirmed INTEGER NOT NULL,
                RemovedAtUtc TEXT NULL,
                FirstImportedAtUtc TEXT NOT NULL
            );
            INSERT INTO VocabularyEntries_old (Id, LearnerId, DisplayText, NormalizedText, IsActive, IsPhraseConfirmed, RemovedAtUtc, FirstImportedAtUtc)
            SELECT Id, LearnerId, DisplayText, NormalizedText, IsActive, IsPhraseConfirmed, RemovedAtUtc, FirstImportedAtUtc FROM VocabularyEntries;
            DROP TABLE VocabularyEntries;
            ALTER TABLE VocabularyEntries_old RENAME TO VocabularyEntries;

            CREATE TABLE PracticeSessions_old (
                Id TEXT NOT NULL CONSTRAINT PK_PracticeSessions PRIMARY KEY,
                LearnerId TEXT NOT NULL,
                StartedAtUtc TEXT NOT NULL,
                CompletedAtUtc TEXT NULL,
                Status INTEGER NOT NULL,
                WordsAttempted INTEGER NOT NULL,
                WordsCompleted INTEGER NOT NULL,
                AccuracyPercent TEXT NOT NULL,
                ElapsedMilliseconds INTEGER NOT NULL
            );
            INSERT INTO PracticeSessions_old (Id, LearnerId, StartedAtUtc, CompletedAtUtc, Status, WordsAttempted, WordsCompleted, AccuracyPercent, ElapsedMilliseconds)
            SELECT Id, LearnerId, StartedAtUtc, CompletedAtUtc, Status, WordsAttempted, WordsCompleted, AccuracyPercent, ElapsedMilliseconds FROM PracticeSessions;
            DROP TABLE PracticeSessions;
            ALTER TABLE PracticeSessions_old RENAME TO PracticeSessions;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_VocabularyEntries_LearnerId_NormalizedText",
            table: "VocabularyEntries",
            columns: new[] { "LearnerId", "NormalizedText" },
            unique: true);
    }
}