using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;

using ProofReader.Services;

using static Microsoft.UI.Reactor.Factories;
using static ProofReader.Views.Ui;

namespace ProofReader.Views;

record SettingsProps(ApiSettings Settings, Action<ApiSettings> OnSaved, Action OnCancel);

class SettingsView : Component<SettingsProps>
{
    enum Status { Unknown, Progress, Success, Failure }

    public override Element Render()
    {
        var saved = Props.Settings;
        var (url, setUrl) = UseState(saved.Url != "" ? saved.Url : "https://generativelanguage.googleapis.com/v1beta/openai/");
        var (key, setKey) = UseState(saved.Key);
        var (model, setModel) = UseState(saved.Model != "" ? saved.Model : "gemini-2.5-flash");
        var (status, setStatus) = UseState(Status.Unknown);
        var testId = UseRef(0);

        var edited = new ApiSettings(url, key, model);
        bool testing = status == Status.Progress;

        Action<string> Edit(Action<string> set) => value =>
        {
            testId.Current++;
            set(value);
            setStatus(Status.Unknown);
        };

        async void Test()
        {
            int id = ++testId.Current;
            setStatus(Status.Progress);
            string reply = await ChatApi.SendAsync([new ChatMessage("user", "Hello")], edited);
            if (id == testId.Current)
            {
                setStatus(reply == "" ? Status.Failure : Status.Success);
            }
        }

        return VStack(20,
            VStack(
                HStack(8,
                    Icon(FontIcon("\uE713", fontSize: 24)),
                    Subtitle("Configuration")).Margin(bottom: 8),
                TextBlock("ProofReader works with any Model Provider that supports an OpenAI-compatible API (e.g., OpenAI, Gemini, Ollama).")
                    .FontSize(12).TextWrapping().Foreground(Theme.SecondaryText)),

            VStack(16,
                TextBox(url, Edit(setUrl), header: "API URL"),
                PasswordBox(key, Edit(setKey)).Header("API Key"),
                TextBox(model, Edit(setModel), header: "Model")),

            HStack(10,
                Button(Label("\uE968", testing ? "Testing..." : "Test Connection", testing), Test)
                    .IsEnabled(!testing && edited.IsComplete).AutomationName("Test Connection"),
                status switch
                {
                    Status.Success => TextBlock("Connection Successful").FontSize(12).Foreground(Theme.SystemSuccess).VAlign(VerticalAlignment.Center),
                    Status.Failure => TextBlock("Connection Failed").FontSize(12).Foreground(Theme.SystemCritical).VAlign(VerticalAlignment.Center),
                    _ => null,
                }),

            Divider(),

            HStack(8,
                saved.IsComplete ? Button("Cancel", Props.OnCancel) : null,
                Button(Label("\uE74E", "Save & Close"), () =>
                {
                    AppSettings.Save(edited);
                    Props.OnSaved(edited);
                }).AccentButton().IsEnabled(status == Status.Success).AutomationName("Save & Close")).HAlign(HorizontalAlignment.Right));
    }
}
