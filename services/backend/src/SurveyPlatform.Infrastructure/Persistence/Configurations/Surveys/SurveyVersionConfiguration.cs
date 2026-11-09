using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveyVersionConfiguration : IEntityTypeConfiguration<SurveyVersion>
{
    public void Configure(EntityTypeBuilder<SurveyVersion> builder)
    {
        builder.ToTable("SurveyVersions", table => table.HasCheckConstraint("CK_SurveyVersions_Number", "\"Number\" > 0"));
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.SurveyId, x.Number }).IsUnique();
        builder.HasMany(x => x.Sections).WithOne(x => x.Version).HasForeignKey(x => x.SurveyVersionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Translations).WithOne(x => x.Version).HasForeignKey(x => x.SurveyVersionId).OnDelete(DeleteBehavior.Cascade);
    }
}
