using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveyQuestionTranslation : AuditableEntity
{
    private SurveyQuestionTranslation() { }
    internal SurveyQuestionTranslation(SurveyQuestion question, string language, string text, string? helpText)
    {
        Question = question; SurveyQuestionId = question.Id; LanguageCode = language;
        Text = DefinitionValidation.Text(text, 2000, nameof(text));
        HelpText = DefinitionValidation.OptionalText(helpText, 4000);
    }

    public Guid SurveyQuestionId { get; private set; }
    public SurveyQuestion Question { get; private set; } = null!;
    public string LanguageCode { get; private set; } = string.Empty;
    public string Text { get; private set; } = string.Empty;
    public string? HelpText { get; private set; }
}
