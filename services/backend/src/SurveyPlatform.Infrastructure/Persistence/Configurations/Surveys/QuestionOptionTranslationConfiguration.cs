using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class QuestionOptionTranslationConfiguration : IEntityTypeConfiguration<QuestionOptionTranslation>
{
    public void Configure(EntityTypeBuilder<QuestionOptionTranslation> builder)
    {
        builder.ToTable("QuestionOptionTranslations", table => table.HasCheckConstraint("CK_QuestionOptionTranslations_Language", "\"LanguageCode\" IN ('ar', 'en')"));
        builder.Property(x => x.LanguageCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Label).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => new { x.QuestionOptionId, x.LanguageCode }).IsUnique();
    }
}
