using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveySectionTranslation : AuditableEntity
{
    private SurveySectionTranslation() { }
    internal SurveySectionTranslation(SurveySection section, string language, string title, string? description)
    {
        Section = section; SurveySectionId = section.Id; LanguageCode = language;
        Title = DefinitionValidation.Text(title, 300, nameof(title));
        Description = DefinitionValidation.OptionalText(description, 4000);
    }

    public Guid SurveySectionId { get; private set; }
    public SurveySection Section { get; private set; } = null!;
    public string LanguageCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
}
