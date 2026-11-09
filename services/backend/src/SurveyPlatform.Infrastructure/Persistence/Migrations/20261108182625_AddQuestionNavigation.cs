using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveyPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionNavigation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DefaultNavigationAction",
                table: "SurveyQuestions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Continue");

            migrationBuilder.AddColumn<Guid>(
                name: "DefaultNextQuestionId",
                table: "SurveyQuestions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NavigationAction",
                table: "QuestionOptions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Continue");

            migrationBuilder.AddColumn<Guid>(
                name: "NextQuestionId",
                table: "QuestionOptions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "QuestionScoreRoutes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SurveyQuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MinValue = table.Column<int>(type: "integer", nullable: false),
                    MaxValue = table.Column<int>(type: "integer", nullable: false),
                    NavigationAction = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    NextQuestionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionScoreRoutes", x => x.Id);
                    table.CheckConstraint("CK_QuestionScoreRoutes_Navigation", "(\"NavigationAction\" = 'GoToQuestion' AND \"NextQuestionId\" IS NOT NULL) OR (\"NavigationAction\" = 'EndSurvey' AND \"NextQuestionId\" IS NULL)");
                    table.CheckConstraint("CK_QuestionScoreRoutes_Range", "\"MinValue\" <= \"MaxValue\"");
                    table.ForeignKey(
                        name: "FK_QuestionScoreRoutes_SurveyQuestions_NextQuestionId",
                        column: x => x.NextQuestionId,
                        principalTable: "SurveyQuestions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_QuestionScoreRoutes_SurveyQuestions_SurveyQuestionId",
                        column: x => x.SurveyQuestionId,
                        principalTable: "SurveyQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyQuestions_DefaultNextQuestionId",
                table: "SurveyQuestions",
                column: "DefaultNextQuestionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SurveyQuestions_Navigation",
                table: "SurveyQuestions",
                sql: "(\"DefaultNavigationAction\" = 'GoToQuestion' AND \"DefaultNextQuestionId\" IS NOT NULL) OR (\"DefaultNavigationAction\" IN ('Continue', 'EndSurvey') AND \"DefaultNextQuestionId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionOptions_NextQuestionId",
                table: "QuestionOptions",
                column: "NextQuestionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuestionOptions_Navigation",
                table: "QuestionOptions",
                sql: "(\"NavigationAction\" = 'GoToQuestion' AND \"NextQuestionId\" IS NOT NULL) OR (\"NavigationAction\" IN ('Continue', 'EndSurvey') AND \"NextQuestionId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionScoreRoutes_NextQuestionId",
                table: "QuestionScoreRoutes",
                column: "NextQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionScoreRoutes_SurveyQuestionId_MinValue_MaxValue",
                table: "QuestionScoreRoutes",
                columns: new[] { "SurveyQuestionId", "MinValue", "MaxValue" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_QuestionOptions_SurveyQuestions_NextQuestionId",
                table: "QuestionOptions",
                column: "NextQuestionId",
                principalTable: "SurveyQuestions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SurveyQuestions_SurveyQuestions_DefaultNextQuestionId",
                table: "SurveyQuestions",
                column: "DefaultNextQuestionId",
                principalTable: "SurveyQuestions",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QuestionOptions_SurveyQuestions_NextQuestionId",
                table: "QuestionOptions");

            migrationBuilder.DropForeignKey(
                name: "FK_SurveyQuestions_SurveyQuestions_DefaultNextQuestionId",
                table: "SurveyQuestions");

            migrationBuilder.DropTable(
                name: "QuestionScoreRoutes");

            migrationBuilder.DropIndex(
                name: "IX_SurveyQuestions_DefaultNextQuestionId",
                table: "SurveyQuestions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SurveyQuestions_Navigation",
                table: "SurveyQuestions");

            migrationBuilder.DropIndex(
                name: "IX_QuestionOptions_NextQuestionId",
                table: "QuestionOptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_QuestionOptions_Navigation",
                table: "QuestionOptions");

            migrationBuilder.DropColumn(
                name: "DefaultNavigationAction",
                table: "SurveyQuestions");

            migrationBuilder.DropColumn(
                name: "DefaultNextQuestionId",
                table: "SurveyQuestions");

            migrationBuilder.DropColumn(
                name: "NavigationAction",
                table: "QuestionOptions");

            migrationBuilder.DropColumn(
                name: "NextQuestionId",
                table: "QuestionOptions");
        }
    }
}
