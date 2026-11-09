namespace SurveyPlatform.Domain.Surveys;

public sealed class SurveyInvitationSettings
{
    private SurveyInvitationSettings() { }
    internal SurveyInvitationSettings(Survey survey) { Survey = survey; }

    public Survey Survey { get; private set; } = null!;
    public InvitationChannel Channels { get; private set; } = InvitationChannel.Email;
    public int IntervalMinutes { get; private set; } = 60;
    public string TimeZoneId { get; private set; } = "UTC";
    public bool IsEnabled { get; private set; }

    public void Configure(InvitationChannel channels, int intervalMinutes, string timeZoneId)
    {
        if (Survey.IsArchived) throw new InvalidOperationException("An archived survey cannot be configured.");
        const InvitationChannel supported = InvitationChannel.Email | InvitationChannel.WhatsApp;
        if (channels == 0 || (channels & ~supported) != 0) throw new ArgumentOutOfRangeException(nameof(channels));
        if (intervalMinutes < 1) throw new ArgumentOutOfRangeException(nameof(intervalMinutes));
        var zone = DefinitionValidation.Text(timeZoneId, 100, nameof(timeZoneId));
        if (zone != "UTC" && !TimeZoneInfo.TryConvertIanaIdToWindowsId(zone, out _))
            throw new ArgumentException("Use a recognized IANA time zone, such as Africa/Cairo.", nameof(timeZoneId));
        Channels = channels;
        IntervalMinutes = intervalMinutes;
        TimeZoneId = zone;
    }

    public void Enable()
    {
        if (!Survey.IsActive) throw new InvalidOperationException("Automatic invitations require an active survey.");
        IsEnabled = true;
    }

    public void Disable() => IsEnabled = false;
}
