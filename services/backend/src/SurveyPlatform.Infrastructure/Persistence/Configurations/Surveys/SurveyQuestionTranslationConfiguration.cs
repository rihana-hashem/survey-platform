using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveyQuestionTranslationConfiguration : IEntityTypeConfiguration<SurveyQuestionTranslation>
{
    public void Configure(EntityTypeBuilder<SurveyQuestionTranslation> builder)
    {
        builder.ToTable("SurveyQuestionTranslations", table => table.HasCheckConstraint("CK_SurveyQuestionTranslations_Language", "\"LanguageCode\" IN ('ar', 'en')"));
        builder.Property(x => x.LanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Text).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.HelpText).HasMaxLength(4000);
        builder.HasIndex(x => new { x.SurveyQuestionId, x.LanguageCode }).IsUnique();
    }
}
