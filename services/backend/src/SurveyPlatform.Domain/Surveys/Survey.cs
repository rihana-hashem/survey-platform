using SurveyPlatform.Domain.Common;

namespace SurveyPlatform.Domain.Surveys;

public sealed class Survey : AuditableEntity
{
    private readonly List<SurveyVersion> _versions = [];
    private Survey() { }

    public Survey(string code, string name)
    {
        Code = DefinitionValidation.Text(code, 100, nameof(code)).ToUpperInvariant();
        Name = DefinitionValidation.Text(name, 200, nameof(name));
        InvitationSettings = new SurveyInvitationSettings(this);
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public SurveyStatus Status { get; private set; }
    public bool IsDraft => Status == SurveyStatus.Draft;
    public bool IsActive => Status == SurveyStatus.Active;
    public bool IsArchived => Status == SurveyStatus.Archived;
    public IReadOnlyCollection<SurveyVersion> Versions => _versions.AsReadOnly();
    public SurveyInvitationSettings InvitationSettings { get; private set; } = null!;

    public SurveyVersion AddVersion(int number)
    {
        if (IsArchived) throw new InvalidOperationException("An archived survey cannot be edited.");
        if (number < 1 || _versions.Any(x => x.Number == number)) throw new ArgumentException("Version numbers must be positive and unique.");
        var version = new SurveyVersion(this, number);
        _versions.Add(version);
        return version;
    }

    public void Activate()
    {
        if (IsArchived || !_versions.Any(x => x.IsPublished))
            throw new InvalidOperationException("Activation requires a published version and a non-archived survey.");
        Status = SurveyStatus.Active;
    }

    public void Archive()
    {
        InvitationSettings.Disable();
        Status = SurveyStatus.Archived;
    }
}
