using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveySectionTranslationConfiguration : IEntityTypeConfiguration<SurveySectionTranslation>
{
    public void Configure(EntityTypeBuilder<SurveySectionTranslation> builder)
    {
        builder.ToTable("SurveySectionTranslations", table => table.HasCheckConstraint("CK_SurveySectionTranslations_Language", "\"LanguageCode\" IN ('ar', 'en')"));
        builder.Property(x => x.LanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.HasIndex(x => new { x.SurveySectionId, x.LanguageCode }).IsUnique();
    }
}
