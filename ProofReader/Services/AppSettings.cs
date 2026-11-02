using Windows.Foundation.Collections;
using Windows.Storage;

namespace ProofReader.Services;

record ApiSettings(string Url, string Key, string Model)
{
    public bool IsComplete => Url != "" && Key != "" && Model != "";
}

static class AppSettings
{
    const string DefaultUrl = "https://generativelanguage.googleapis.com/v1beta/openai/";
    const string DefaultModel = "gemini-3.8-flash";

    static IPropertySet Values => ApplicationData.Current.LocalSettings.Values;

    public static ApiSettings Load() => new(
        Get("apiUrl", DefaultUrl),
        Get("apiKey", ""),
        Get("model", DefaultModel));

    public static void Save(ApiSettings settings)
    {
        Values["apiUrl"] = settings.Url;
        Values["apiKey"] = settings.Key;
        Values["model"] = settings.Model;
    }

    static string Get(string key, string fallback) =>
        Values.TryGetValue(key, out var value) && value is string text && text != "" ? text : fallback;
}
