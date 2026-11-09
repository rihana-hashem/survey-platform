using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.UnitTests;

public class SurveyDefinitionTests
{
    [Fact]
    public void InvitationSettings_ShouldDefaultToDisabledHourlyEmail()
    {
        var survey = new Survey("demo", "Demo survey");
        Assert.Equal(InvitationChannel.Email, survey.InvitationSettings.Channels);
        Assert.Equal(60, survey.InvitationSettings.IntervalMinutes);
        Assert.Equal("UTC", survey.InvitationSettings.TimeZoneId);
        Assert.False(survey.InvitationSettings.IsEnabled);
        Assert.Equal(7, survey.Id.Version);
        Assert.Throws<InvalidOperationException>(() => survey.InvitationSettings.Enable());
    }

    [Fact]
    public void Publish_ShouldLockDefinitionAndAllowBothInvitationChannels()
    {
        var survey = new Survey("demo", "Demo survey");
        var version = survey.AddVersion(1);
        version.AddTranslation("en", "Feedback");
        version.AddTranslation("ar", "تقييم الخدمة");
        var section = version.AddSection(1);
        section.AddTranslation("en", "Experience");
        section.AddTranslation("ar", "التجربة");
        var question = section.AddQuestion("recommend", QuestionType.Nps, 1, true);
        question.AddTranslation("en", "Would you recommend us?");
        question.AddTranslation("ar", "هل توصي بخدماتنا؟");
        Assert.Equal(0, question.MinValue);
        Assert.Equal(10, question.MaxValue);
        version.Publish(DateTimeOffset.UtcNow);
        Assert.Throws<InvalidOperationException>(() => version.AddSection(2));
        Assert.Throws<InvalidOperationException>(() => section.AddQuestion("new", QuestionType.Text, 2));
        Assert.Throws<InvalidOperationException>(() => question.AddTranslation("en", "Changed"));
        survey.Activate();
        survey.InvitationSettings.Configure(InvitationChannel.Email | InvitationChannel.WhatsApp, 60, "Africa/Cairo");
        survey.InvitationSettings.Enable();
        Assert.Equal(InvitationChannel.Email | InvitationChannel.WhatsApp, survey.InvitationSettings.Channels);
        Assert.True(survey.InvitationSettings.IsEnabled);
        survey.Archive();
        Assert.False(survey.InvitationSettings.IsEnabled);
        Assert.Throws<InvalidOperationException>(() => survey.AddVersion(2));
    }

    [Theory]
    [InlineData(0, 60, "UTC")]
    [InlineData(4, 60, "UTC")]
    [InlineData(1, 0, "UTC")]
    [InlineData(1, 60, "invalid-zone")]
    public void Configure_ShouldRejectInvalidInvitationSettings(int channels, int interval, string zone)
    {
        var survey = new Survey("demo", "Demo survey");
        Assert.ThrowsAny<ArgumentException>(() => survey.InvitationSettings.Configure((InvitationChannel)channels, interval, zone));
    }

    [Fact]
    public void Publish_ShouldRejectIncompleteTranslationsAndChoiceOptions()
    {
        var version = new Survey("demo", "Demo survey").AddVersion(1);
        version.AddTranslation("en", "Feedback");
        var section = version.AddSection(1);
        var question = section.AddQuestion("choice", QuestionType.SingleChoice, 1);
        Assert.Throws<InvalidOperationException>(() => version.Publish(DateTimeOffset.UtcNow));
        section.AddTranslation("en", "Experience");
        question.AddTranslation("en", "Choose an option");
        Assert.Throws<InvalidOperationException>(() => version.Publish(DateTimeOffset.UtcNow));
        question.AddOption("yes", 1).AddTranslation("en", "Yes");
        var secondOption = question.AddOption("no", 2);
        Assert.Throws<InvalidOperationException>(() => version.Publish(DateTimeOffset.UtcNow));
        secondOption.AddTranslation("en", "No");
        version.Publish(DateTimeOffset.UtcNow);
        Assert.Throws<InvalidOperationException>(() => secondOption.AddTranslation("ar", "لا"));
    }

    [Fact]
    public void Definitions_ShouldRejectDuplicatesAndInvalidQuestionRanges()
    {
        var survey = new Survey("demo", "Demo survey");
        var version = survey.AddVersion(1);
        Assert.Throws<ArgumentException>(() => survey.AddVersion(1));
        version.AddTranslation("EN", "Feedback");
        Assert.Throws<ArgumentException>(() => version.AddTranslation("en", "Duplicate"));
        Assert.Throws<ArgumentException>(() => version.AddTranslation("fr", "Unsupported"));
        var section = version.AddSection(1);
        Assert.Throws<ArgumentException>(() => version.AddSection(1));
        var text = section.AddQuestion("comment", QuestionType.Text, 1);
        Assert.Throws<InvalidOperationException>(() => text.AddOption("option", 1));
        Assert.Throws<ArgumentException>(() => section.AddQuestion("invalid", QuestionType.Rating, 2, minValue: 5, maxValue: 1));
        Assert.Throws<ArgumentException>(() => section.AddQuestion("invalid", QuestionType.Nps, 2, minValue: 1));
        Assert.Throws<ArgumentException>(() => section.AddQuestion("COMMENT", QuestionType.Text, 2));
    }
}
