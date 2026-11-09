using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveyQuestionConfiguration : IEntityTypeConfiguration<SurveyQuestion>
{
    public void Configure(EntityTypeBuilder<SurveyQuestion> builder)
    {
        builder.ToTable("SurveyQuestions", table =>
        {
            table.HasCheckConstraint("CK_SurveyQuestions_Position", "\"Position\" > 0");
            table.HasCheckConstraint("CK_SurveyQuestions_Navigation", "(\"DefaultNavigationAction\" = 'GoToQuestion' AND \"DefaultNextQuestionId\" IS NOT NULL) OR (\"DefaultNavigationAction\" IN ('Continue', 'EndSurvey') AND \"DefaultNextQuestionId\" IS NULL)");
            table.HasCheckConstraint("CK_SurveyQuestions_Range", "(\"Type\" = 'Nps' AND \"MinValue\" IS NOT NULL AND \"MaxValue\" IS NOT NULL AND \"MinValue\" = 0 AND \"MaxValue\" = 10) OR (\"Type\" = 'Rating' AND \"MinValue\" IS NOT NULL AND \"MaxValue\" IS NOT NULL AND \"MinValue\" < \"MaxValue\") OR (\"Type\" IN ('Text', 'SingleChoice', 'MultipleChoice') AND \"MinValue\" IS NULL AND \"MaxValue\" IS NULL)");
        });
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.DefaultNavigationAction).HasConversion<string>().HasMaxLength(30).HasDefaultValue(QuestionNavigationAction.Continue);
        builder.HasOne<SurveyQuestion>().WithMany().HasForeignKey(x => x.DefaultNextQuestionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.SurveySectionId, x.Position }).IsUnique();
        builder.HasIndex(x => new { x.SurveySectionId, x.Code }).IsUnique();
        builder.HasMany(x => x.Options).WithOne(x => x.Question).HasForeignKey(x => x.SurveyQuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Translations).WithOne(x => x.Question).HasForeignKey(x => x.SurveyQuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.ScoreRoutes).WithOne(x => x.Question).HasForeignKey(x => x.SurveyQuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}
