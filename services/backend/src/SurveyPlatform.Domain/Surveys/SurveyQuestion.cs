using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveyQuestion : AuditableEntity
{
    private readonly List<QuestionOption> _options = [];
    private readonly List<SurveyQuestionTranslation> _translations = [];
    private readonly List<QuestionScoreRoute> _scoreRoutes = [];
    private SurveyQuestion() { }
    internal SurveyQuestion(SurveySection section, string code, QuestionType type, int position, bool isRequired, int? minValue, int? maxValue)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (type == QuestionType.Nps)
        {
            if ((minValue.HasValue && minValue != 0) || (maxValue.HasValue && maxValue != 10))
                throw new ArgumentException("NPS has a fixed range of 0 to 10.");
            minValue = 0; maxValue = 10;
        }
        else if (type == QuestionType.Rating)
        {
            minValue ??= 1; maxValue ??= 5;
            if (minValue >= maxValue) throw new ArgumentException("Rating minimum must be below its maximum.");
        }
        else if (minValue.HasValue || maxValue.HasValue) throw new ArgumentException("Only rating and NPS questions have numeric ranges.");
        Section = section; SurveySectionId = section.Id;
        Code = DefinitionValidation.Text(code, 100, nameof(code)).ToUpperInvariant();
        Type = type; Position = position; IsRequired = isRequired; MinValue = minValue; MaxValue = maxValue;
    }

    public Guid SurveySectionId { get; private set; }
    public SurveySection Section { get; private set; } = null!;
    public string Code { get; private set; } = string.Empty;
    public QuestionType Type { get; private set; }
    public bool IsSingleChoice => Type == QuestionType.SingleChoice;
    public bool IsChoiceQuestion => Type is QuestionType.SingleChoice or QuestionType.MultipleChoice;
    public bool IsScoreQuestion => Type is QuestionType.Rating or QuestionType.Nps;
    public int Position { get; private set; }
    public bool IsRequired { get; private set; }
    public int? MinValue { get; private set; }
    public int? MaxValue { get; private set; }
    public QuestionNavigationAction DefaultNavigationAction { get; private set; }
    public Guid? DefaultNextQuestionId { get; private set; }
    public IReadOnlyCollection<QuestionScoreRoute> ScoreRoutes => _scoreRoutes.AsReadOnly();
    public IReadOnlyCollection<QuestionOption> Options => _options.AsReadOnly();
    public IReadOnlyCollection<SurveyQuestionTranslation> Translations => _translations.AsReadOnly();

    public QuestionOption AddOption(string code, int position)
    {
        Section.Version.EnsureEditable();
        if (!IsChoiceQuestion) throw new InvalidOperationException("Only choice questions accept options.");
        var normalizedCode = DefinitionValidation.Text(code, 100, nameof(code)).ToUpperInvariant();
        if (position < 1 || _options.Any(x => x.Position == position || x.Code == normalizedCode))
            throw new ArgumentException("Option codes and positive positions must be unique.");
        var option = new QuestionOption(this, normalizedCode, position);
        _options.Add(option);
        return option;
    }

    public void SetDefaultNextQuestion(SurveyQuestion target)
    {
        Section.Version.EnsureEditable();
        ArgumentNullException.ThrowIfNull(target);
        Section.Version.ValidateNavigationTarget(this, target.Id);
        DefaultNavigationAction = QuestionNavigationAction.GoToQuestion;
        DefaultNextQuestionId = target.Id;
    }

    public void EndSurveyByDefault()
    {
        Section.Version.EnsureEditable();
        DefaultNavigationAction = QuestionNavigationAction.EndSurvey;
        DefaultNextQuestionId = null;
    }

    public void UseDefaultOrder()
    {
        Section.Version.EnsureEditable();
        DefaultNavigationAction = QuestionNavigationAction.Continue;
        DefaultNextQuestionId = null;
    }

    public QuestionScoreRoute AddScoreRoute(int minValue, int maxValue, SurveyQuestion target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return AddScoreRoute(minValue, maxValue, QuestionNavigationAction.GoToQuestion, target.Id);
    }

    public QuestionScoreRoute AddScoreEndRoute(int minValue, int maxValue)
        => AddScoreRoute(minValue, maxValue, QuestionNavigationAction.EndSurvey, null);

    public void RemoveScoreRoute(Guid routeId)
    {
        Section.Version.EnsureEditable();
        var route = _scoreRoutes.SingleOrDefault(x => x.Id == routeId)
            ?? throw new ArgumentException("Score route does not belong to this question.", nameof(routeId));
        _scoreRoutes.Remove(route);
    }

    private QuestionScoreRoute AddScoreRoute(int minValue, int maxValue, QuestionNavigationAction action, Guid? targetId)
    {
        Section.Version.EnsureEditable();
        if (!IsScoreQuestion) throw new InvalidOperationException("Only NPS and rating questions accept score routes.");
        if (minValue > maxValue || minValue < MinValue || maxValue > MaxValue)
            throw new ArgumentException("Score route must fit within the question's inclusive score range.");
        if (_scoreRoutes.Any(x => minValue <= x.MaxValue && maxValue >= x.MinValue))
            throw new ArgumentException("Score ranges must not overlap.");
        if (targetId.HasValue) Section.Version.ValidateNavigationTarget(this, targetId.Value);
        var route = new QuestionScoreRoute(this, minValue, maxValue, action, targetId);
        _scoreRoutes.Add(route);
        return route;
    }

    public void AddTranslation(string languageCode, string text, string? helpText = null)
    {
        Section.Version.EnsureEditable();
        var language = DefinitionValidation.Language(languageCode);
        if (_translations.Any(x => x.LanguageCode == language)) throw new ArgumentException("Translation already exists.");
        _translations.Add(new SurveyQuestionTranslation(this, language, text, helpText));
    }
}
