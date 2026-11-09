using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveyPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OwnSurveyInvitationSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InvitationChannels",
                table: "Surveys",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "InvitationIntervalMinutes",
                table: "Surveys",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<string>(
                name: "InvitationTimeZoneId",
                table: "Surveys",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "UTC");

            migrationBuilder.AddColumn<bool>(
                name: "InvitationsEnabled",
                table: "Surveys",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE "Surveys" AS survey
                SET "InvitationChannels" = settings."Channels",
                    "InvitationIntervalMinutes" = settings."IntervalMinutes",
                    "InvitationTimeZoneId" = settings."TimeZoneId",
                    "InvitationsEnabled" = settings."IsEnabled"
                FROM "SurveyInvitationSettings" AS settings
                WHERE settings."SurveyId" = survey."Id";
                """);

            migrationBuilder.DropTable(name: "SurveyInvitationSettings");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Surveys_InvitationChannels",
                table: "Surveys",
                sql: "\"InvitationChannels\" IN (1, 2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Surveys_InvitationInterval",
                table: "Surveys",
                sql: "\"InvitationIntervalMinutes\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Surveys_InvitationChannels",
                table: "Surveys");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Surveys_InvitationInterval",
                table: "Surveys");

            migrationBuilder.CreateTable(
                name: "SurveyInvitationSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SurveyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Channels = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    IntervalMinutes = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    TimeZoneId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SurveyInvitationSettings", x => x.Id);
                    table.CheckConstraint("CK_SurveyInvitationSettings_Channels", "\"Channels\" IN (1, 2, 3)");
                    table.CheckConstraint("CK_SurveyInvitationSettings_Interval", "\"IntervalMinutes\" > 0");
                    table.ForeignKey(
                        name: "FK_SurveyInvitationSettings_Surveys_SurveyId",
                        column: x => x.SurveyId,
                        principalTable: "Surveys",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyInvitationSettings_SurveyId",
                table: "SurveyInvitationSettings",
                column: "SurveyId",
                unique: true);

            // Owned settings no longer have a separate identity or audit history.
            // Reconstruct those fields from the owner when reverting the schema.
            migrationBuilder.Sql("""
                INSERT INTO "SurveyInvitationSettings"
                    ("Id", "SurveyId", "Channels", "IntervalMinutes", "TimeZoneId", "IsEnabled",
                     "CreatedAtUtc", "CreatedBy", "UpdatedAtUtc", "UpdatedBy")
                SELECT "Id", "Id", "InvitationChannels", "InvitationIntervalMinutes", "InvitationTimeZoneId",
                    "InvitationsEnabled", "CreatedAtUtc", "CreatedBy", "UpdatedAtUtc", "UpdatedBy"
                FROM "Surveys";
                """);

            migrationBuilder.DropColumn(name: "InvitationChannels", table: "Surveys");
            migrationBuilder.DropColumn(name: "InvitationIntervalMinutes", table: "Surveys");
            migrationBuilder.DropColumn(name: "InvitationTimeZoneId", table: "Surveys");
            migrationBuilder.DropColumn(name: "InvitationsEnabled", table: "Surveys");
        }
    }
}
