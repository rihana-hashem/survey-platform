using Microsoft.EntityFrameworkCore;
using SurveyPlatform.Application.Abstractions;
using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Infrastructure.Persistence;

public class SurveyPlatformDbContext(
    DbContextOptions<SurveyPlatformDbContext> options,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : DbContext(options), IApplicationDbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SurveyPlatformDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAudit();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyAudit();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAudit()
    {
        ChangeTracker.DetectChanges();
        var now = timeProvider.GetUtcNow();
        var actor = currentUser.UserId;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(x => x.CreatedAtUtc).CurrentValue = now;
                entry.Property(x => x.CreatedBy).CurrentValue = actor;
                entry.Property(x => x.UpdatedAtUtc).CurrentValue = null;
                entry.Property(x => x.UpdatedBy).CurrentValue = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.CreatedAtUtc).IsModified = false;
                entry.Property(x => x.CreatedBy).IsModified = false;
                entry.Property(x => x.UpdatedAtUtc).CurrentValue = now;
                entry.Property(x => x.UpdatedBy).CurrentValue = actor;
            }
        }
    }
}
