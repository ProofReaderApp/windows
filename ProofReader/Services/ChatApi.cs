using System.Net.Http.Json;
using System.Text.RegularExpressions;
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

record ChatReply(string Text, string Error)
{
    public bool Failed => Error != "";

    public static ChatReply Fail(string error) => new("", error);
}

static partial class ChatApi
{
    static readonly HttpClient Client = new();

    [GeneratedRegex(@"<(think|thought)>.*?</\1>", RegexOptions.Singleline)]
    private static partial Regex Reasoning();

    public static async Task<ChatReply> SendAsync(IReadOnlyList<ChatMessage> messages, ApiSettings settings, CancellationToken cancel = default)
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
                return ChatReply.Fail(string.Format(Strings.Get("ApiError"), (int)response.StatusCode));
            }

            var result = await response.Content.ReadFromJsonAsync(ChatJson.Default.ChatResponse, cancel);
            string content = result?.Choices?.FirstOrDefault()?.Message?.Content ?? "";
            string text = Reasoning().Replace(content, "").Trim();
            return text == "" ? ChatReply.Fail(Strings.Get("EmptyResponse")) : new(text, "");
        }
        catch (Exception exception)
        {
            return ChatReply.Fail(exception.Message);
        }
    }
}
