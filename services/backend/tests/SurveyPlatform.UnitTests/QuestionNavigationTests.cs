using SurveyPlatform.Domain.Surveys;

namespace SurveyPlatform.UnitTests;

public class QuestionNavigationTests
{
    [Fact]
    public void ServiceBranches_ShouldRejoinWithoutShowingUnselectedFollowUp()
    {
        var (version, section) = CreateVersion();
        var service = AddQuestion(section, "service", QuestionType.SingleChoice, 1);
        var meals = AddQuestion(section, "meals", QuestionType.Text, 2);
        var crew = AddQuestion(section, "crew", QuestionType.Text, 3);
        var comments = AddQuestion(section, "comments", QuestionType.Text, 4);
        var mealsOption = AddOption(service, "meals", 1);
        var crewOption = AddOption(service, "crew", 2);
        mealsOption.SetNextQuestion(meals);
        crewOption.SetNextQuestion(crew);
        meals.SetDefaultNextQuestion(comments);
        crew.SetDefaultNextQuestion(comments);
        comments.EndSurveyByDefault();
        version.Publish(DateTimeOffset.UtcNow);

        Assert.Same(meals, version.GetNextQuestion(service.Id, mealsOption.Id));
        Assert.Same(crew, version.GetNextQuestion(service.Id, crewOption.Id));
        Assert.Same(comments, version.GetNextQuestion(meals.Id));
        Assert.Same(comments, version.GetNextQuestion(crew.Id));
        Assert.Null(version.GetNextQuestion(comments.Id));
        Assert.Throws<InvalidOperationException>(() => mealsOption.UseQuestionDefault());
        Assert.Throws<InvalidOperationException>(() => meals.UseDefaultOrder());
    }

    [Fact]
    public void DefaultNavigation_ShouldSupportContinueJumpEndAndOptionOverrides()
    {
        var (version, section) = CreateVersion();
        var first = AddQuestion(section, "first", QuestionType.SingleChoice, 1);
        var second = AddQuestion(section, "second", QuestionType.Text, 2);
        var last = AddQuestion(section, "last", QuestionType.Text, 3);
        var option = AddOption(first, "selected", 1);
        Assert.Same(second, version.GetNextQuestion(first.Id, option.Id));
        first.SetDefaultNextQuestion(last);
        Assert.Same(last, version.GetNextQuestion(first.Id, option.Id));
        option.EndSurvey();
        Assert.Null(version.GetNextQuestion(first.Id, option.Id));
        option.SetNextQuestion(second);
        Assert.Same(second, version.GetNextQuestion(first.Id, option.Id));
        option.UseQuestionDefault();
        first.EndSurveyByDefault();
        Assert.Null(version.GetNextQuestion(first.Id, option.Id));
        first.UseDefaultOrder();
        Assert.Same(second, version.GetNextQuestion(first.Id, option.Id));
        Assert.Null(version.GetNextQuestion(last.Id));
    }

    [Theory]
    [InlineData(0, "LOW")]
    [InlineData(6, "LOW")]
    [InlineData(7, "MIDDLE")]
    [InlineData(8, "MIDDLE")]
    [InlineData(9, "HIGH")]
    [InlineData(10, "HIGH")]
    public void NpsRoutes_ShouldUseInclusiveRanges(int score, string expectedCode)
    {
        var (version, section) = CreateVersion();
        var nps = AddQuestion(section, "nps", QuestionType.Nps, 1);
        var low = AddQuestion(section, "low", QuestionType.Text, 2);
        var middle = AddQuestion(section, "middle", QuestionType.Text, 3);
        var high = AddQuestion(section, "high", QuestionType.Text, 4);
        nps.AddScoreRoute(0, 6, low);
        nps.AddScoreRoute(7, 8, middle);
        nps.AddScoreRoute(9, 10, high);
        version.Publish(DateTimeOffset.UtcNow);
        Assert.Equal(expectedCode, version.GetNextQuestion(nps.Id, score: score)?.Code);
        Assert.Throws<InvalidOperationException>(() => nps.RemoveScoreRoute(nps.ScoreRoutes.First().Id));
    }

    [Fact]
    public void RatingRoutes_ShouldSupportEndAndDefaultForUnmatchedOrMissingScores()
    {
        var (version, section) = CreateVersion();
        var rating = AddQuestion(section, "rating", QuestionType.Rating, 1);
        var followUp = AddQuestion(section, "follow", QuestionType.Text, 2);
        var route = rating.AddScoreEndRoute(4, 5);
        Assert.Null(version.GetNextQuestion(rating.Id, score: 4));
        Assert.Same(followUp, version.GetNextQuestion(rating.Id, score: 3));
        Assert.Same(followUp, version.GetNextQuestion(rating.Id));
        rating.RemoveScoreRoute(route.Id);
        Assert.Same(followUp, version.GetNextQuestion(rating.Id, score: 4));
    }

    [Fact]
    public void Routing_ShouldRejectInvalidTargetsInputsAndRanges()
    {
        var (version, section) = CreateVersion();
        var nps = AddQuestion(section, "nps", QuestionType.Nps, 1);
        var single = AddQuestion(section, "single", QuestionType.SingleChoice, 2);
        var multiple = AddQuestion(section, "multiple", QuestionType.MultipleChoice, 3);
        var option = AddOption(single, "option", 1);
        var multipleOption = AddOption(multiple, "option", 1);
        var otherSection = version.AddSection(2);
        otherSection.AddTranslation("en", "Later section");
        var later = AddQuestion(otherSection, "later", QuestionType.Text, 1);
        var (_, foreignSection) = CreateVersion();
        var foreign = AddQuestion(foreignSection, "foreign", QuestionType.Text, 1);
        Assert.Throws<InvalidOperationException>(() => single.SetDefaultNextQuestion(single));
        Assert.Throws<InvalidOperationException>(() => option.SetNextQuestion(nps));
        Assert.Throws<InvalidOperationException>(() => option.SetNextQuestion(foreign));
        Assert.Throws<InvalidOperationException>(() => multipleOption.SetNextQuestion(later));
        Assert.Throws<InvalidOperationException>(() => multipleOption.EndSurvey());
        Assert.Throws<InvalidOperationException>(() => later.SetDefaultNextQuestion(multiple));
        option.SetNextQuestion(later);
        Assert.Same(later, version.GetNextQuestion(single.Id, option.Id));
        nps.AddScoreRoute(0, 6, single);
        Assert.Throws<ArgumentException>(() => nps.AddScoreEndRoute(6, 8));
        Assert.Throws<ArgumentException>(() => nps.AddScoreEndRoute(-1, 2));
        Assert.Throws<ArgumentException>(() => nps.AddScoreEndRoute(9, 11));
        Assert.Throws<ArgumentException>(() => nps.AddScoreEndRoute(8, 7));
        Assert.Throws<InvalidOperationException>(() => single.AddScoreEndRoute(0, 1));
        Assert.Throws<ArgumentException>(() => version.GetNextQuestion(single.Id, Guid.CreateVersion7()));
        Assert.Throws<ArgumentOutOfRangeException>(() => version.GetNextQuestion(nps.Id, score: 11));
        Assert.Throws<ArgumentOutOfRangeException>(() => version.GetNextQuestion(single.Id, score: 1));
        Assert.Throws<ArgumentException>(() => version.GetNextQuestion(foreign.Id));
    }

    [Fact]
    public void Publish_ShouldRevalidateNavigationReadFromPersistence()
    {
        var (version, section) = CreateVersion();
        var question = AddQuestion(section, "source", QuestionType.Text, 1);
        // Simulate invalid persisted routing bypassing the public domain methods.
        typeof(SurveyQuestion).GetProperty(nameof(SurveyQuestion.DefaultNavigationAction))!
            .SetValue(question, QuestionNavigationAction.GoToQuestion);
        typeof(SurveyQuestion).GetProperty(nameof(SurveyQuestion.DefaultNextQuestionId))!
            .SetValue(question, question.Id);
        Assert.Throws<InvalidOperationException>(() => version.Publish(DateTimeOffset.UtcNow));
        Assert.True(version.IsDraft);
    }

    private static (SurveyVersion Version, SurveySection Section) CreateVersion()
    {
        var version = new Survey("demo", "Demo survey").AddVersion(1);
        version.AddTranslation("en", "Feedback");
        var section = version.AddSection(1);
        section.AddTranslation("en", "Experience");
        return (version, section);
    }

    private static SurveyQuestion AddQuestion(SurveySection section, string code, QuestionType type, int position)
    {
        var question = section.AddQuestion(code, type, position);
        question.AddTranslation("en", code);
        return question;
    }

    private static QuestionOption AddOption(SurveyQuestion question, string code, int position)
    {
        var option = question.AddOption(code, position);
        option.AddTranslation("en", code);
        return option;
    }
}
