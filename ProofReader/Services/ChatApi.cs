using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ProofReader.Services;

record ChatMessage(string Role, string Content);

record ChatRequest(string Model, IReadOnlyList<ChatMessage> Messages);

record ChatResponse(ChatChoice[]? Choices);

record ChatChoice(ChatMessage? Message);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ChatRequest))]
[JsonSerializable(typeof(ChatResponse))]
partial class ChatJson : JsonSerializerContext;

static class ChatApi
{
    static readonly HttpClient Client = new();

    public static async Task<string> SendAsync(IReadOnlyList<ChatMessage> messages, ApiSettings settings, CancellationToken cancel = default)
    {
        string url = settings.Url.TrimEnd('/');
        if (!url.EndsWith("/chat/completions"))
        {
            url += "/chat/completions";
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(new ChatRequest(settings.Model, messages), ChatJson.Default.ChatRequest),
            };
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + settings.Key);

            using var response = await Client.SendAsync(request, cancel);
            if (!response.IsSuccessStatusCode)
            {
                return "";
            }

            var result = await response.Content.ReadFromJsonAsync(ChatJson.Default.ChatResponse, cancel);
            return result?.Choices?.FirstOrDefault()?.Message?.Content ?? "";
        }
        catch
        {
            return "";
        }
    }
}
