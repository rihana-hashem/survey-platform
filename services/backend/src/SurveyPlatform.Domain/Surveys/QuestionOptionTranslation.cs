using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class QuestionOptionTranslation : AuditableEntity
{
    private QuestionOptionTranslation() { }
    internal QuestionOptionTranslation(QuestionOption option, string language, string label)
    {
        Option = option; QuestionOptionId = option.Id; LanguageCode = language;
        Label = DefinitionValidation.Text(label, 500, nameof(label));
    }

    public Guid QuestionOptionId { get; private set; }
    public QuestionOption Option { get; private set; } = null!;
    public string LanguageCode { get; private set; } = string.Empty;
    public string Label { get; private set; } = string.Empty;
}
