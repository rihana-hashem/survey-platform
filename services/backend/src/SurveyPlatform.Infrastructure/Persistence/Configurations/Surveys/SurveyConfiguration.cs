using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.Infrastructure.Persistence.Configurations.Surveys;

public sealed class SurveyConfiguration : IEntityTypeConfiguration<Survey>
{
    public void Configure(EntityTypeBuilder<Survey> builder)
    {
        builder.ToTable("Surveys", table =>
        {
            table.HasCheckConstraint("CK_Surveys_InvitationChannels", "\"InvitationChannels\" IN (1, 2, 3)");
            table.HasCheckConstraint("CK_Surveys_InvitationInterval", "\"InvitationIntervalMinutes\" > 0");
        });
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasMany(x => x.Versions).WithOne(x => x.Survey).HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Restrict);
        builder.OwnsOne(x => x.InvitationSettings, settings =>
        {
            settings.WithOwner(x => x.Survey);
            settings.Property(x => x.Channels).HasConversion<int>().HasColumnName("InvitationChannels");
            settings.Property(x => x.IntervalMinutes).HasColumnName("InvitationIntervalMinutes");
            settings.Property(x => x.TimeZoneId).HasColumnName("InvitationTimeZoneId").HasMaxLength(100).IsRequired();
            settings.Property(x => x.IsEnabled).HasColumnName("InvitationsEnabled");
        });
        builder.Navigation(x => x.InvitationSettings).IsRequired();
    }
}
