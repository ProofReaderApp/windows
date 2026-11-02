using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml.Controls;

using ProofReader.Services;

using static Microsoft.UI.Reactor.Factories;

namespace ProofReader.Views;

class MainView : Component
{
    public override Element Render()
    {
        var (settings, setSettings) = UseState(AppSettings.Load());
        var (editing, setEditing) = UseState(false);

        bool showSettings = editing || !settings.IsComplete;

        return ScrollViewer(Border(VStack(
            Component<ProofreadingView, ProofreadingProps>(
                new(settings, setEditing)).IsVisible(!showSettings),
            showSettings
                ? Component<SettingsView, SettingsProps>(new(
                    settings,
                    saved =>
                    {
                        setSettings(saved);
                        setEditing(false);
                    },
                    () => setEditing(false)))
                : null))
            .Padding(20).Width(showSettings ? 500 : 400))
            .Set(scroller => scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden);
    }
}
