using Windows.Foundation.Collections;
using Windows.Storage;

namespace ProofReader.Services;

record ApiSettings(string Url, string Key, string Model)
{
    public bool IsComplete => Url != "" && Key != "" && Model != "";
}

static class AppSettings
{
    static IPropertySet Values => ApplicationData.Current.LocalSettings.Values;

    public static ApiSettings Load() => new(Get("apiUrl"), Get("apiKey"), Get("model"));

    public static void Save(ApiSettings settings)
    {
        Values["apiUrl"] = settings.Url;
        Values["apiKey"] = settings.Key;
        Values["model"] = settings.Model;
    }

    static string Get(string key) =>
        Values.TryGetValue(key, out var value) && value is string text ? text : "";
}
