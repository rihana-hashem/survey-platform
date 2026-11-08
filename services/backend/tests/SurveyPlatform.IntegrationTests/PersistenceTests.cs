using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using SurveyPlatform.Application.Abstractions;
using SurveyPlatform.Domain.Common;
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
            Assert.Empty(db.Model.GetEntityTypes());
            await db.Database.MigrateAsync();
            Assert.Single(await db.Database.GetAppliedMigrationsAsync());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            var tables = await db.Database.SqlQueryRaw<string>(
                "SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public'").ToListAsync();
            Assert.Equal(["__EFMigrationsHistory"], tables);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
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
