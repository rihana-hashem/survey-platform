using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using SurveyPlatform.Application.Abstractions;
using SurveyPlatform.Domain.Common;
using SurveyPlatform.Domain.Surveys;
using SurveyPlatform.Infrastructure.Persistence;

namespace SurveyPlatform.IntegrationTests;

public class PersistenceTests
{
    private static DbContextOptions<SurveyPlatformDbContext> CreateOptions()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Test.json", optional: false)
            .Build();
        var connection = Environment.GetEnvironmentVariable("SURVEY_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connection))
        {
            connection = configuration.GetConnectionString("SurveyPlatform");
        }

        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:SurveyPlatform in appsettings.Test.json or set SURVEY_TEST_POSTGRES.");
        }
        var builder = new NpgsqlConnectionStringBuilder(connection)
        {
            Database = $"survey_test_{Guid.NewGuid():N}"
        };
        return new DbContextOptionsBuilder<SurveyPlatformDbContext>().UseNpgsql(builder.ConnectionString).Options;
    }

    [Fact]
    public async Task InitialBaseline_ShouldCreateOnlyMigrationHistory()
    {
        await using var db = new SurveyPlatformDbContext(CreateOptions(), new TestUser(), TimeProvider.System);
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261107202119_InitialBaseline");
            Assert.Single(await db.Database.GetAppliedMigrationsAsync());
            var tables = await db.Database.SqlQueryRaw<string>(
                "SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public'").ToListAsync();
            Assert.Equal(["__EFMigrationsHistory"], tables);
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.True(await db.Surveys.CountAsync() == 0);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task SurveyDefinition_ShouldRoundTripTranslationsSettingsAndPublishedState()
    {
        await using var db = new SurveyPlatformDbContext(CreateOptions(), new TestUser(), TimeProvider.System);
        try
        {
            await db.Database.MigrateAsync();
            var survey = new Survey("demo", "Demo survey");
            var version = survey.AddVersion(1);
            version.AddTranslation("en", "Feedback");
            version.AddTranslation("ar", "تقييم الخدمة");
            var section = version.AddSection(1);
            section.AddTranslation("en", "Experience");
            section.AddTranslation("ar", "التجربة");
            var question = section.AddQuestion("choice", QuestionType.SingleChoice, 1, true);
            question.AddTranslation("en", "Choose");
            question.AddTranslation("ar", "اختر");
            foreach (var (code, position, label) in new[] { ("yes", 1, "نعم"), ("no", 2, "لا") })
            {
                var option = question.AddOption(code, position);
                option.AddTranslation("en", code);
                option.AddTranslation("ar", label);
            }
            version.Publish(DateTimeOffset.UtcNow);
            survey.Activate();
            survey.InvitationSettings.Configure(InvitationChannel.Email | InvitationChannel.WhatsApp, 60, "Africa/Cairo");
            survey.InvitationSettings.Enable();
            db.Surveys.Add(survey);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var saved = await db.Surveys
                .Include(x => x.InvitationSettings)
                .Include(x => x.Versions).ThenInclude(x => x.Translations)
                .Include(x => x.Versions).ThenInclude(x => x.Sections).ThenInclude(x => x.Translations)
                .Include(x => x.Versions).ThenInclude(x => x.Sections).ThenInclude(x => x.Questions).ThenInclude(x => x.Translations)
                .Include(x => x.Versions).ThenInclude(x => x.Sections).ThenInclude(x => x.Questions).ThenInclude(x => x.Options).ThenInclude(x => x.Translations)
                .AsSplitQuery().SingleAsync();
            Assert.Equal(InvitationChannel.Email | InvitationChannel.WhatsApp, saved.InvitationSettings.Channels);
            Assert.True(saved.InvitationSettings.IsEnabled);
            Assert.NotEqual(default, saved.CreatedAtUtc);
            var savedVersion = Assert.Single(saved.Versions);
            Assert.Equal("تقييم الخدمة", savedVersion.Translations.Single(x => x.LanguageCode == "ar").Title);
            Assert.Equal(2, Assert.Single(Assert.Single(savedVersion.Sections).Questions).Options.Count);
            Assert.Throws<InvalidOperationException>(() => savedVersion.AddSection(2));

            // A duplicate survey code must also be rejected by the database.
            db.Surveys.Add(new Survey("demo", "Duplicate"));
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task QuestionNavigation_ShouldPersistAndResolveTheSelectedBranch()
    {
        await using var db = new SurveyPlatformDbContext(CreateOptions(), new TestUser(), TimeProvider.System);
        try
        {
            await db.Database.MigrateAsync();
            var survey = new Survey("navigation", "Synthetic branching survey");
            var version = survey.AddVersion(1);
            version.AddTranslation("en", "Feedback");
            var section = version.AddSection(1);
            section.AddTranslation("en", "Experience");
            var nps = section.AddQuestion("nps", QuestionType.Nps, 1);
            var service = section.AddQuestion("service", QuestionType.SingleChoice, 2);
            var meals = section.AddQuestion("meals", QuestionType.Text, 3);
            var crew = section.AddQuestion("crew", QuestionType.Text, 4);
            var comments = section.AddQuestion("comments", QuestionType.Text, 5);
            foreach (var question in section.Questions) question.AddTranslation("en", question.Code);
            var mealsOption = service.AddOption("meals", 1);
            mealsOption.AddTranslation("en", "Meals");
            var crewOption = service.AddOption("crew", 2);
            crewOption.AddTranslation("en", "Cabin crew");
            mealsOption.SetNextQuestion(meals);
            crewOption.SetNextQuestion(crew);
            service.SetDefaultNextQuestion(comments);
            meals.SetDefaultNextQuestion(comments);
            crew.SetDefaultNextQuestion(comments);
            comments.EndSurveyByDefault();
            nps.AddScoreRoute(0, 6, service);
            nps.AddScoreEndRoute(9, 10);
            version.Publish(DateTimeOffset.UtcNow);
            db.Surveys.Add(survey);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var saved = await db.SurveyVersions
                .Include(x => x.Survey)
                .Include(x => x.Translations)
                .Include(x => x.Sections).ThenInclude(x => x.Translations)
                .Include(x => x.Sections).ThenInclude(x => x.Questions).ThenInclude(x => x.Translations)
                .Include(x => x.Sections).ThenInclude(x => x.Questions).ThenInclude(x => x.Options).ThenInclude(x => x.Translations)
                .Include(x => x.Sections).ThenInclude(x => x.Questions).ThenInclude(x => x.ScoreRoutes)
                .AsSplitQuery().SingleAsync();
            Assert.Equal(service.Id, saved.GetNextQuestion(nps.Id, score: 6)?.Id);
            Assert.Null(saved.GetNextQuestion(nps.Id, score: 10));
            Assert.Equal(meals.Id, saved.GetNextQuestion(service.Id, mealsOption.Id)?.Id);
            Assert.Equal(crew.Id, saved.GetNextQuestion(service.Id, crewOption.Id)?.Id);
            Assert.Equal(comments.Id, saved.GetNextQuestion(meals.Id)?.Id);
            Assert.Equal(comments.Id, saved.GetNextQuestion(service.Id)?.Id);
            Assert.Null(saved.GetNextQuestion(comments.Id));
            var savedNps = Assert.Single(saved.Sections).Questions.Single(x => x.Id == nps.Id);
            Assert.All(savedNps.ScoreRoutes, route => Assert.NotEqual(default, route.CreatedAtUtc));
            Assert.Throws<InvalidOperationException>(() => savedNps.RemoveScoreRoute(savedNps.ScoreRoutes.First().Id));
            var invalidTarget = Guid.CreateVersion7();
            var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "QuestionOptions" SET "NextQuestionId" = {invalidTarget} WHERE "Id" = {mealsOption.Id};
                """));
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [Fact]
    public async Task OwnedSettingsChange_ShouldAuditSurveyWithoutChangingCreationAudit()
    {
        var clock = new TestClock();
        var user = new TestUser();
        await using var db = new SurveyPlatformDbContext(CreateOptions(), user, clock);
        try
        {
            await db.Database.MigrateAsync();
            db.Surveys.Add(new Survey("owned", "Owned settings"));
            await db.SaveChangesAsync();
            var createdAt = clock.Now;
            db.ChangeTracker.Clear();
            // Owned settings are loaded automatically with the owner.
            var survey = await db.Surveys.SingleAsync();
            Assert.Same(survey, survey.InvitationSettings.Survey);
            Assert.True(db.Entry(survey.InvitationSettings).Metadata.IsOwned());
            clock.Now = clock.Now.AddHours(1);
            user.UserId = "settings-admin";
            survey.InvitationSettings.Configure(InvitationChannel.WhatsApp, 30, "Africa/Cairo");
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            survey = await db.Surveys.SingleAsync();
            Assert.Equal(createdAt, survey.CreatedAtUtc);
            Assert.Null(survey.CreatedBy);
            Assert.Equal(clock.Now, survey.UpdatedAtUtc);
            Assert.Equal("settings-admin", survey.UpdatedBy);
            Assert.Equal(InvitationChannel.WhatsApp, survey.InvitationSettings.Channels);
            clock.Now = clock.Now.AddHours(1);
            survey.InvitationSettings.Configure(InvitationChannel.Email, 60, "UTC");
            db.SaveChanges();
            db.ChangeTracker.Clear();
            survey = await db.Surveys.SingleAsync();
            Assert.Equal(clock.Now, survey.UpdatedAtUtc);
            Assert.Equal(createdAt, survey.CreatedAtUtc);
            var tables = await db.Database.SqlQueryRaw<string>(
                "SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public'").ToListAsync();
            Assert.DoesNotContain("SurveyInvitationSettings", tables);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [Fact]
    public async Task OwnershipMigration_ShouldPreserveSettingsAcrossUpgradeAndDowngrade()
    {
        await using var db = new SurveyPlatformDbContext(CreateOptions(), new TestUser(), TimeProvider.System);
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261108121204_AddSurveyDefinitions");
            var id = Guid.CreateVersion7();
            var settingsId = Guid.CreateVersion7();
            var now = DateTimeOffset.UtcNow;
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Surveys" ("Id", "Code", "Name", "Status", "CreatedAtUtc")
                VALUES ({id}, 'MIGRATION', 'Synthetic migration survey', 'Active', {now});
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "SurveyInvitationSettings"
                    ("Id", "SurveyId", "Channels", "IntervalMinutes", "TimeZoneId", "IsEnabled", "CreatedAtUtc")
                VALUES ({settingsId}, {id}, 3, 30, 'Africa/Cairo', true, {now});
                """);
            await migrator.MigrateAsync();
            var survey = await db.Surveys.SingleAsync();
            Assert.Equal(InvitationChannel.Email | InvitationChannel.WhatsApp, survey.InvitationSettings.Channels);
            Assert.Equal(30, survey.InvitationSettings.IntervalMinutes);
            Assert.Equal("Africa/Cairo", survey.InvitationSettings.TimeZoneId);
            Assert.True(survey.InvitationSettings.IsEnabled);
            await migrator.MigrateAsync("20261108121204_AddSurveyDefinitions");
            Assert.Equal(30, await db.Database.SqlQueryRaw<int>(
                "SELECT \"IntervalMinutes\" AS \"Value\" FROM \"SurveyInvitationSettings\"").SingleAsync());
            await migrator.MigrateAsync();
            db.ChangeTracker.Clear();
            survey = await db.Surveys.SingleAsync();
            Assert.Equal(InvitationChannel.Email | InvitationChannel.WhatsApp, survey.InvitationSettings.Channels);
            Assert.True(survey.InvitationSettings.IsEnabled);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [Fact]
    public async Task SaveChanges_ShouldAuditInsertAndUpdateAndPreserveCreationFields()
    {
        var clock = new TestClock();
        var user = new TestUser();
        await using var db = new AuditTestContext(CreateOptions(), user, clock);
        try
        {
            await db.Database.EnsureCreatedAsync();
            var entity = new TestEntity { Name = "Synthetic record" };
            Assert.NotEqual(Guid.Empty, entity.Id);
            db.Add(entity);
            await ((IApplicationDbContext)db).SaveChangesAsync();
            var createdAt = clock.Now;
            Assert.Equal(createdAt, entity.CreatedAtUtc);
            Assert.Null(entity.CreatedBy);
            Assert.Null(entity.UpdatedAtUtc);

            clock.Now = clock.Now.AddHours(1);
            user.UserId = "demo-user";
            entity.Name = "Updated record";
            db.Entry(entity).Property(x => x.CreatedAtUtc).CurrentValue = clock.Now;
            db.Entry(entity).Property(x => x.CreatedBy).CurrentValue = "tampered";
            db.SaveChanges();
            db.ChangeTracker.Clear();
            var saved = await db.Set<TestEntity>().SingleAsync();
            Assert.Equal(createdAt, saved.CreatedAtUtc);
            Assert.Null(saved.CreatedBy);
            Assert.Equal(clock.Now, saved.UpdatedAtUtc);
            Assert.Equal("demo-user", saved.UpdatedBy);

            clock.Now = clock.Now.AddHours(1);
            saved.Name = "Updated asynchronously";
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            saved = await db.Set<TestEntity>().SingleAsync();
            Assert.Equal(clock.Now, saved.UpdatedAtUtc);
            Assert.Equal(createdAt, saved.CreatedAtUtc);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class TestUser : ICurrentUser
    {
        public string? UserId { get; set; }
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TestEntity : AuditableEntity
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class AuditTestContext(
        DbContextOptions<SurveyPlatformDbContext> options, ICurrentUser user, TimeProvider clock)
        : SurveyPlatformDbContext(options, user, clock)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<TestEntity>();
        }
    }
}
