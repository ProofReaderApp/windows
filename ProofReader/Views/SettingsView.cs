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

            ChatReply reply = await ChatApi.SendAsync([new ChatMessage("user", "Hello")], edited, cancel.Token);
            if (request.Current != cancel)
            {
                return;
            }
            request.Current = null;
            setStatus(reply.Failed ? Status.Failure : Status.Success);
        }

        return VStack(20,
            VStack(
                HStack(8,
                    Icon(FontIcon("\uE713", fontSize: 24)),
                    Subtitle(Strings.Get("Configuration"))).Margin(bottom: 8),
                TextBlock(Strings.Get("ConfigurationHint"))
                    .FontSize(12).TextWrapping().Foreground(Theme.SecondaryText)),

            VStack(16,
                TextBox(edited.Url, url => Update(edited with { Url = url }), header: Strings.Get("ApiUrl")),
                PasswordBox(edited.Key, key => Update(edited with { Key = key })).Header(Strings.Get("ApiKey")),
                TextBox(edited.Model, model => Update(edited with { Model = model }), header: Strings.Get("Model"))),

            HStack(10,
                Button(
                    HStack(8,
                        testing ? ProgressRing().IsActive().Size(16, 16) : Icon(FontIcon("\uE968", fontSize: 16)),
                        TextBlock(testing ? Strings.Get("Cancel") : Strings.Get("TestConnection"))),
                    testing ? CancelTest : Test)
                    .IsEnabled(edited.IsComplete).AutomationName(testing ? Strings.Get("Cancel") : Strings.Get("TestConnection")),
                status switch
                {
                    Status.Success => TextBlock(Strings.Get("ConnectionSuccessful")).FontSize(12).Foreground(Theme.SystemSuccess).VAlign(VerticalAlignment.Center),
                    Status.Failure => TextBlock(Strings.Get("ConnectionFailed")).FontSize(12).Foreground(Theme.SystemCritical).VAlign(VerticalAlignment.Center),
                    _ => null,
                }),

            Border(Empty()).Height(1).Background(Theme.DividerStroke),

            HStack(8,
                Props.Settings.IsComplete
                    ? Button(Strings.Get("Cancel"), () =>
                    {
                        CancelTest();
                        Props.OnCancel();
                    }).AutomationName(Strings.Get("Cancel"))
                    : null,
                Button(
                    HStack(8, Icon(FontIcon("\uE74E", fontSize: 16)), TextBlock(Strings.Get("SaveAndClose"))),
                    () =>
                    {
                        AppSettings.Save(edited);
                        Props.OnSaved(edited);
                    }).AccentButton().IsEnabled(status == Status.Success).AutomationName(Strings.Get("SaveAndClose"))).HAlign(HorizontalAlignment.Right));
    }
}
