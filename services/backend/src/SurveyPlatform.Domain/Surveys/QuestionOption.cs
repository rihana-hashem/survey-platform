using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class QuestionOption : AuditableEntity
{
    private readonly List<QuestionOptionTranslation> _translations = [];
    private QuestionOption() { }
    internal QuestionOption(SurveyQuestion question, string code, int position) { Question = question; SurveyQuestionId = question.Id; Code = code; Position = position; }

    public Guid SurveyQuestionId { get; private set; }
    public SurveyQuestion Question { get; private set; } = null!;
    public string Code { get; private set; } = string.Empty;
    public int Position { get; private set; }
    public QuestionNavigationAction NavigationAction { get; private set; }
    public Guid? NextQuestionId { get; private set; }
    public IReadOnlyCollection<QuestionOptionTranslation> Translations => _translations.AsReadOnly();

    public void SetNextQuestion(SurveyQuestion target)
    {
        EnsureRoutingEditable();
        ArgumentNullException.ThrowIfNull(target);
        Question.Section.Version.ValidateNavigationTarget(Question, target.Id);
        NavigationAction = QuestionNavigationAction.GoToQuestion;
        NextQuestionId = target.Id;
    }

    public void EndSurvey()
    {
        EnsureRoutingEditable();
        NavigationAction = QuestionNavigationAction.EndSurvey;
        NextQuestionId = null;
    }

    public void UseQuestionDefault()
    {
        EnsureRoutingEditable();
        NavigationAction = QuestionNavigationAction.Continue;
        NextQuestionId = null;
    }

    private void EnsureRoutingEditable()
    {
        Question.Section.Version.EnsureEditable();
        if (!Question.IsSingleChoice) throw new InvalidOperationException("Option routing is supported only for single-choice questions.");
    }

    public void AddTranslation(string languageCode, string label)
    {
        Question.Section.Version.EnsureEditable();
        var language = DefinitionValidation.Language(languageCode);
        if (_translations.Any(x => x.LanguageCode == language)) throw new ArgumentException("Translation already exists.");
        _translations.Add(new QuestionOptionTranslation(this, language, label));
    }
}
