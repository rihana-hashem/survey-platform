using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveyVersionTranslation : AuditableEntity
{
    private SurveyVersionTranslation() { }
    internal SurveyVersionTranslation(SurveyVersion version, string language, string title, string? introduction, string? completionMessage)
    {
        Version = version; SurveyVersionId = version.Id; LanguageCode = language;
        Title = DefinitionValidation.Text(title, 300, nameof(title));
        Introduction = DefinitionValidation.OptionalText(introduction, 4000);
        CompletionMessage = DefinitionValidation.OptionalText(completionMessage, 4000);
    }

    public Guid SurveyVersionId { get; private set; }
    public SurveyVersion Version { get; private set; } = null!;
    public string LanguageCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Introduction { get; private set; }
    public string? CompletionMessage { get; private set; }
}
