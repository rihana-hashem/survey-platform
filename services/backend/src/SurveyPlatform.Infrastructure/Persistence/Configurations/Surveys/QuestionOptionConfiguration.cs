using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class QuestionOptionConfiguration : IEntityTypeConfiguration<QuestionOption>
{
    public void Configure(EntityTypeBuilder<QuestionOption> builder)
    {
        builder.ToTable("QuestionOptions", table =>
        {
            table.HasCheckConstraint("CK_QuestionOptions_Position", "\"Position\" > 0");
            table.HasCheckConstraint("CK_QuestionOptions_Navigation", "(\"NavigationAction\" = 'GoToQuestion' AND \"NextQuestionId\" IS NOT NULL) OR (\"NavigationAction\" IN ('Continue', 'EndSurvey') AND \"NextQuestionId\" IS NULL)");
        });
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.NavigationAction).HasConversion<string>().HasMaxLength(30).HasDefaultValue(QuestionNavigationAction.Continue);
        builder.HasOne<SurveyQuestion>().WithMany().HasForeignKey(x => x.NextQuestionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.SurveyQuestionId, x.Position }).IsUnique();
        builder.HasIndex(x => new { x.SurveyQuestionId, x.Code }).IsUnique();
        builder.HasMany(x => x.Translations).WithOne(x => x.Option).HasForeignKey(x => x.QuestionOptionId).OnDelete(DeleteBehavior.Cascade);
    }
}
