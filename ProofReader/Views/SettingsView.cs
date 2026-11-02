using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;

using ProofReader.Services;

using static Microsoft.UI.Reactor.Factories;

namespace ProofReader.Views;

record SettingsProps(ApiSettings Settings, Action<ApiSettings> OnSaved, Action OnCancel);

class SettingsView : Component<SettingsProps>
{
    enum Status { Unknown, Progress, Success, Failure }

    public override Element Render()
    {
        var (edited, setEdited) = UseState(Props.Settings);
        var (status, setStatus) = UseState(Status.Unknown);
        var request = UseRef<CancellationTokenSource?>(null);

        UseEffect(() => () => request.Current?.Cancel());

        bool testing = status == Status.Progress;

        void CancelTest()
        {
            request.Current?.Cancel();
            request.Current = null;
            setStatus(Status.Unknown);
        }

        void Update(ApiSettings next)
        {
            CancelTest();
            setEdited(next);
        }

        async void Test()
        {
            var cancel = new CancellationTokenSource();
            request.Current = cancel;
            setStatus(Status.Progress);

            string reply = await ChatApi.SendAsync([new ChatMessage("user", "Hello")], edited, cancel.Token);
            if (request.Current != cancel)
            {
                return;
            }
            request.Current = null;
            setStatus(reply == "" ? Status.Failure : Status.Success);
        }

        return VStack(20,
            VStack(
                HStack(8,
                    Icon(FontIcon("\uE713", fontSize: 24)),
                    Subtitle("Configuration")).Margin(bottom: 8),
                TextBlock("ProofReader works with any Model Provider that supports an OpenAI-compatible API (e.g., OpenAI, Gemini, Ollama).")
                    .FontSize(12).TextWrapping().Foreground(Theme.SecondaryText)),

            VStack(16,
                TextBox(edited.Url, url => Update(edited with { Url = url }), header: "API URL"),
                PasswordBox(edited.Key, key => Update(edited with { Key = key })).Header("API Key"),
                TextBox(edited.Model, model => Update(edited with { Model = model }), header: "Model")),

            HStack(10,
                Button(
                    HStack(8,
                        testing ? ProgressRing().IsActive().Size(16, 16) : Icon(FontIcon("\uE968", fontSize: 16)),
                        TextBlock(testing ? "Cancel" : "Test Connection")),
                    testing ? CancelTest : Test)
                    .IsEnabled(edited.IsComplete).AutomationName(testing ? "Cancel" : "Test Connection"),
                status switch
                {
                    Status.Success => TextBlock("Connection Successful").FontSize(12).Foreground(Theme.SystemSuccess).VAlign(VerticalAlignment.Center),
                    Status.Failure => TextBlock("Connection Failed").FontSize(12).Foreground(Theme.SystemCritical).VAlign(VerticalAlignment.Center),
                    _ => null,
                }),

            Border(Empty()).Height(1).Background(Theme.DividerStroke),

            HStack(8,
                Props.Settings.IsComplete
                    ? Button("Cancel", () =>
                    {
                        CancelTest();
                        Props.OnCancel();
                    })
                    : null,
                Button(
                    HStack(8, Icon(FontIcon("\uE74E", fontSize: 16)), TextBlock("Save & Close")),
                    () =>
                    {
                        AppSettings.Save(edited);
                        Props.OnSaved(edited);
                    }).AccentButton().IsEnabled(status == Status.Success).AutomationName("Save & Close")).HAlign(HorizontalAlignment.Right));
    }
}
