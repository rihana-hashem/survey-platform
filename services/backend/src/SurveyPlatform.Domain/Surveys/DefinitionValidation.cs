namespace SurveyPlatform.Domain.Surveys;

internal static class DefinitionValidation
{
    public static string Text(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        value = value.Trim();
        if (value.Length > maxLength) throw new ArgumentException($"Maximum length is {maxLength}.", name);
        return value;
    }

    public static string Language(string value)
    {
        var language = Text(value, 10, nameof(value)).ToLowerInvariant();
        return language is "ar" or "en" ? language : throw new ArgumentException("Supported languages are ar and en.");
    }

    public static string? OptionalText(string? value, int maxLength)
        => string.IsNullOrWhiteSpace(value) ? null : Text(value, maxLength, nameof(value));
}
