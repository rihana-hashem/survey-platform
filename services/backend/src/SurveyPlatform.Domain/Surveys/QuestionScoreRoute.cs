using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class QuestionScoreRoute : AuditableEntity
{
    private QuestionScoreRoute() { }
    internal QuestionScoreRoute(SurveyQuestion question, int minValue, int maxValue, QuestionNavigationAction action, Guid? nextQuestionId)
    {
        Question = question;
        SurveyQuestionId = question.Id;
        MinValue = minValue;
        MaxValue = maxValue;
        NavigationAction = action;
        NextQuestionId = nextQuestionId;
    }

    public Guid SurveyQuestionId { get; private set; }
    public SurveyQuestion Question { get; private set; } = null!;
    public int MinValue { get; private set; }
    public int MaxValue { get; private set; }
    public QuestionNavigationAction NavigationAction { get; private set; }
    public Guid? NextQuestionId { get; private set; }
}
