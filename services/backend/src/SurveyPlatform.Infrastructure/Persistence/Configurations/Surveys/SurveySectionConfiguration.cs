using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveySectionConfiguration : IEntityTypeConfiguration<SurveySection>
{
    public void Configure(EntityTypeBuilder<SurveySection> builder)
    {
        builder.ToTable("SurveySections", table => table.HasCheckConstraint("CK_SurveySections_Position", "\"Position\" > 0"));
        builder.HasIndex(x => new { x.SurveyVersionId, x.Position }).IsUnique();
        builder.HasMany(x => x.Questions).WithOne(x => x.Section).HasForeignKey(x => x.SurveySectionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Translations).WithOne(x => x.Section).HasForeignKey(x => x.SurveySectionId).OnDelete(DeleteBehavior.Cascade);
    }
}
