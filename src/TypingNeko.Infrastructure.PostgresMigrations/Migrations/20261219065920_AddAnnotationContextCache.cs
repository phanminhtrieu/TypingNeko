using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TypingNeko.Infrastructure.PostgresMigrations.Migrations
{
    /// <inheritdoc />
    public partial class AddAnnotationContextCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ContextFetchedAtUtc",
                table: "HypothesisAnnotations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContextMatchLength",
                table: "HypothesisAnnotations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContextMatchStart",
                table: "HypothesisAnnotations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextSentence",
                table: "HypothesisAnnotations",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextStatus",
                table: "HypothesisAnnotations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelectorPrefix",
                table: "HypothesisAnnotations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelectorSuffix",
                table: "HypothesisAnnotations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContextFetchedAtUtc",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "ContextMatchLength",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "ContextMatchStart",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "ContextSentence",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "ContextStatus",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "SelectorPrefix",
                table: "HypothesisAnnotations");

            migrationBuilder.DropColumn(
                name: "SelectorSuffix",
                table: "HypothesisAnnotations");
        }
    }
}
