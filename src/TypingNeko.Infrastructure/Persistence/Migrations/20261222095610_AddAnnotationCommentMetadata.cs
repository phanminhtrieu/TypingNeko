using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TypingNeko.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAnnotationCommentMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AuthorId",
                table: "HypothesisAnnotations",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CommentText",
                table: "HypothesisAnnotations",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AuthorId",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "CommentText",
                table: "HypothesisAnnotations");
        }
    }
}
