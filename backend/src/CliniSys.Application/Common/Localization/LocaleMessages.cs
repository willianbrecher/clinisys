using System.Text.Json;

namespace CliniSys.Application.Common.Localization;

/// <summary>Texts from the embedded locale files, by dot-separated key.</summary>
public static class LocaleMessages
{
    private const string DefaultLocale = "en-US";
    private static readonly string[] SupportedLocales = [DefaultLocale, "pt-BR", "es-ES"];

    /// <summary>Loads the texts of a language, or the English ones when it isn't supported.</summary>
    /// <param name="locale">Language code.</param>
    public static IReadOnlyDictionary<string, string> Load(string locale)
    {
        if (!SupportedLocales.Contains(locale)) locale = DefaultLocale;
        using var stream = typeof(LocaleMessages).Assembly
            .GetManifestResourceStream($"CliniSys.Application.Locales.{locale}.json")!;
        using var doc = JsonDocument.Parse(stream);
        var messages = new Dictionary<string, string>();
        Flatten(doc.RootElement, string.Empty, messages);
        return messages;
    }

    private static void Flatten(JsonElement element, string prefix, Dictionary<string, string> messages)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            messages[prefix] = element.GetString() ?? prefix;
            return;
        }
        foreach (var property in element.EnumerateObject())
            Flatten(property.Value, prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}", messages);
    }
}
