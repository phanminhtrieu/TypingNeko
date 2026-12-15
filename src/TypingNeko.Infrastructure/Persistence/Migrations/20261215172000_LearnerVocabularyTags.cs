using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TypingNeko.Infrastructure.Persistence;

#nullable disable

namespace TypingNeko.Infrastructure.Persistence.Migrations;

[DbContext(typeof(TypingNekoDbContext))]
[Migration("20261215172000_LearnerVocabularyTags")]
public partial class LearnerVocabularyTags : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "VocabularyTagsJson",
            table: "Learners",
            type: "TEXT",
            nullable: true);

        migrationBuilder.Sql("UPDATE Learners SET VocabularyTagsJson = '[\"vocab\"]' WHERE VocabularyTagsJson IS NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "VocabularyTagsJson", table: "Learners");
    }
}
