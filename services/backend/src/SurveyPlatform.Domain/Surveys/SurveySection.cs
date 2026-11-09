using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveySection : AuditableEntity
{
    private readonly List<SurveyQuestion> _questions = [];
    private readonly List<SurveySectionTranslation> _translations = [];
    private SurveySection() { }
    internal SurveySection(SurveyVersion version, int position) { Version = version; SurveyVersionId = version.Id; Position = position; }

    public Guid SurveyVersionId { get; private set; }
    public SurveyVersion Version { get; private set; } = null!;
    public int Position { get; private set; }
    public IReadOnlyCollection<SurveyQuestion> Questions => _questions.AsReadOnly();
    public IReadOnlyCollection<SurveySectionTranslation> Translations => _translations.AsReadOnly();

    public SurveyQuestion AddQuestion(string code, QuestionType type, int position, bool isRequired = false, int? minValue = null, int? maxValue = null)
    {
        Version.EnsureEditable();
        if (position < 1 || _questions.Any(x => x.Position == position)) throw new ArgumentException("Question positions must be positive and unique.");
        var question = new SurveyQuestion(this, code, type, position, isRequired, minValue, maxValue);
        if (_questions.Any(x => x.Code == question.Code)) throw new ArgumentException("Question code already exists.");
        _questions.Add(question);
        return question;
    }

    public void AddTranslation(string languageCode, string title, string? description = null)
    {
        Version.EnsureEditable();
        var language = DefinitionValidation.Language(languageCode);
        if (_translations.Any(x => x.LanguageCode == language)) throw new ArgumentException("Translation already exists.");
        _translations.Add(new SurveySectionTranslation(this, language, title, description));
    }
}
