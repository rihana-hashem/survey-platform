using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class QuestionScoreRouteConfiguration : IEntityTypeConfiguration<QuestionScoreRoute>
{
    public void Configure(EntityTypeBuilder<QuestionScoreRoute> builder)
    {
        builder.ToTable("QuestionScoreRoutes", table =>
        {
            table.HasCheckConstraint("CK_QuestionScoreRoutes_Range", "\"MinValue\" <= \"MaxValue\"");
            table.HasCheckConstraint("CK_QuestionScoreRoutes_Navigation", "(\"NavigationAction\" = 'GoToQuestion' AND \"NextQuestionId\" IS NOT NULL) OR (\"NavigationAction\" = 'EndSurvey' AND \"NextQuestionId\" IS NULL)");
        });
        builder.Property(x => x.NavigationAction).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(x => new { x.SurveyQuestionId, x.MinValue, x.MaxValue }).IsUnique();
        builder.HasOne<SurveyQuestion>().WithMany().HasForeignKey(x => x.NextQuestionId).OnDelete(DeleteBehavior.NoAction);
    }
}
