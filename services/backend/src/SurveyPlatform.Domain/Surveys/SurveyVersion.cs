using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveyVersion : AuditableEntity
{
    private readonly List<SurveySection> _sections = [];
    private readonly List<SurveyVersionTranslation> _translations = [];
    private SurveyVersion() { }
    internal SurveyVersion(Survey survey, int number) { Survey = survey; SurveyId = survey.Id; Number = number; }

    public Guid SurveyId { get; private set; }
    public Survey Survey { get; private set; } = null!;
    public int Number { get; private set; }
    public SurveyVersionStatus Status { get; private set; }
    public bool IsDraft => Status == SurveyVersionStatus.Draft;
    public bool IsPublished => Status == SurveyVersionStatus.Published;
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public IReadOnlyCollection<SurveySection> Sections => _sections.AsReadOnly();
    public IReadOnlyCollection<SurveyVersionTranslation> Translations => _translations.AsReadOnly();

    public void EnsureEditable()
    {
        if (!IsDraft || Survey.IsArchived)
            throw new InvalidOperationException("Only draft versions of non-archived surveys can be edited.");
    }

    public SurveySection AddSection(int position)
    {
        EnsureEditable();
        if (position < 1 || _sections.Any(x => x.Position == position)) throw new ArgumentException("Section positions must be positive and unique.");
        var section = new SurveySection(this, position);
        _sections.Add(section);
        return section;
    }

    public void AddTranslation(string languageCode, string title, string? introduction = null, string? completionMessage = null)
    {
        EnsureEditable();
        var language = DefinitionValidation.Language(languageCode);
        if (_translations.Any(x => x.LanguageCode == language)) throw new ArgumentException("Translation already exists.");
        _translations.Add(new SurveyVersionTranslation(this, language, title, introduction, completionMessage));
    }

    public void Publish(DateTimeOffset publishedAtUtc)
    {
        EnsureEditable();
        if (_translations.Count == 0 || _sections.Count == 0 || _sections.Any(x => x.Questions.Count == 0))
            throw new InvalidOperationException("Publication requires a title and non-empty sections.");
        var questions = _sections.SelectMany(x => x.Questions).ToList();
        if (questions.Select(x => x.Code).Distinct().Count() != questions.Count)
            throw new InvalidOperationException("Question codes must be unique within a version.");
        ValidateNavigation(questions);
        foreach (var language in _translations.Select(x => x.LanguageCode))
        {
            foreach (var section in _sections)
            {
                if (!section.Translations.Any(x => x.LanguageCode == language)) throw new InvalidOperationException("Section translation is missing.");
                foreach (var question in section.Questions)
                {
                    if (!question.Translations.Any(x => x.LanguageCode == language)) throw new InvalidOperationException("Question translation is missing.");
                    if (question.IsChoiceQuestion && question.Options.Count < 2)
                        throw new InvalidOperationException("Choice questions require at least two options.");
                    if (question.Options.Any(x => !x.Translations.Any(t => t.LanguageCode == language)))
                        throw new InvalidOperationException("Option translation is missing.");
                }
            }
        }
        PublishedAtUtc = publishedAtUtc.ToUniversalTime();
        Status = SurveyVersionStatus.Published;
    }

    internal void ValidateNavigationTarget(SurveyQuestion source, Guid targetId)
    {
        var ordered = OrderedQuestions();
        var sourceIndex = ordered.FindIndex(x => x.Id == source.Id);
        var targetIndex = ordered.FindIndex(x => x.Id == targetId);
        if (sourceIndex < 0 || targetIndex <= sourceIndex)
            throw new InvalidOperationException("Navigation targets must belong to this version and follow the source question.");
    }

    public SurveyQuestion? GetNextQuestion(Guid questionId, Guid? selectedOptionId = null, int? score = null)
    {
        var ordered = OrderedQuestions();
        var source = ordered.SingleOrDefault(x => x.Id == questionId)
            ?? throw new ArgumentException("Question does not belong to this version.", nameof(questionId));
        var action = source.DefaultNavigationAction;
        var targetId = source.DefaultNextQuestionId;
        if (selectedOptionId.HasValue)
        {
            if (!source.IsSingleChoice) throw new ArgumentException("A selected option for routing requires a single-choice question.", nameof(selectedOptionId));
            var option = source.Options.SingleOrDefault(x => x.Id == selectedOptionId.Value)
                ?? throw new ArgumentException("Selected option does not belong to the source question.", nameof(selectedOptionId));
            if (option.NavigationAction != QuestionNavigationAction.Continue)
            {
                action = option.NavigationAction;
                targetId = option.NextQuestionId;
            }
        }
        if (score.HasValue)
        {
            if (!source.IsScoreQuestion || score < source.MinValue || score > source.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(score), "Score must fit an NPS or rating question's range.");
            var route = source.ScoreRoutes.SingleOrDefault(x => score >= x.MinValue && score <= x.MaxValue);
            if (route is not null)
            {
                action = route.NavigationAction;
                targetId = route.NextQuestionId;
            }
        }

        if (action == QuestionNavigationAction.EndSurvey) return null;
        if (action == QuestionNavigationAction.GoToQuestion)
        {
            if (!targetId.HasValue) throw new InvalidOperationException("Question destination is missing.");
            ValidateNavigationTarget(source, targetId.Value);
            return ordered.Single(x => x.Id == targetId.Value);
        }
        if (action != QuestionNavigationAction.Continue) throw new InvalidOperationException("Unsupported navigation action.");
        return ordered.SkipWhile(x => x.Id != questionId).Skip(1).FirstOrDefault();
    }

    private List<SurveyQuestion> OrderedQuestions() => _sections.OrderBy(x => x.Position)
        .SelectMany(x => x.Questions.OrderBy(q => q.Position)).ToList();

    private void ValidateNavigation(List<SurveyQuestion> questions)
    {
        foreach (var question in questions)
        {
            ValidateDestination(question, question.DefaultNavigationAction, question.DefaultNextQuestionId);
            foreach (var option in question.Options)
            {
                if (!question.IsSingleChoice && option.NavigationAction != QuestionNavigationAction.Continue)
                    throw new InvalidOperationException("Option routing requires a single-choice question.");
                ValidateDestination(question, option.NavigationAction, option.NextQuestionId);
            }
            var ranges = question.ScoreRoutes.OrderBy(x => x.MinValue).ToList();
            for (var index = 0; index < ranges.Count; index++)
            {
                var route = ranges[index];
                if (!question.IsScoreQuestion || route.MinValue > route.MaxValue ||
                    route.MinValue < question.MinValue || route.MaxValue > question.MaxValue ||
                    (index > 0 && ranges[index - 1].MaxValue >= route.MinValue) ||
                    route.NavigationAction == QuestionNavigationAction.Continue)
                    throw new InvalidOperationException("Score routes must use non-overlapping valid ranges and explicit destinations.");
                ValidateDestination(question, route.NavigationAction, route.NextQuestionId);
            }
        }
    }

    private void ValidateDestination(SurveyQuestion source, QuestionNavigationAction action, Guid? targetId)
    {
        if (!Enum.IsDefined(action) || (action == QuestionNavigationAction.GoToQuestion) != targetId.HasValue)
            throw new InvalidOperationException("Navigation action and destination do not match.");
        if (targetId.HasValue) ValidateNavigationTarget(source, targetId.Value);
    }
}
