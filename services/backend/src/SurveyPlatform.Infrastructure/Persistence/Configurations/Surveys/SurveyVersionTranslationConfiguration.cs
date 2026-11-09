using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveyVersionTranslationConfiguration : IEntityTypeConfiguration<SurveyVersionTranslation>
{
    public void Configure(EntityTypeBuilder<SurveyVersionTranslation> builder)
    {
        builder.ToTable("SurveyVersionTranslations", table => table.HasCheckConstraint("CK_SurveyVersionTranslations_Language", "\"LanguageCode\" IN ('ar', 'en')"));
        builder.Property(x => x.LanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Introduction).HasMaxLength(4000);
        builder.Property(x => x.CompletionMessage).HasMaxLength(4000);
        builder.HasIndex(x => new { x.SurveyVersionId, x.LanguageCode }).IsUnique();
    }
}
