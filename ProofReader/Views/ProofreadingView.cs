using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using Windows.UI;

using ProofReader.Config;
using ProofReader.Services;
using ProofReader.Shell;

using static Microsoft.UI.Reactor.Factories;
using static ProofReader.Views.Ui;

namespace ProofReader.Views;

record ProofreadingProps(ApiSettings Settings, Capture? Capture, Action OnShowSettings, Action OnCopied);

class ProofreadingView : Component<ProofreadingProps>
{
    static readonly uint[] AddedText = [0x107C10, 0x54B054];
    static readonly uint[] AddedBackground = [0xDFF6DD, 0x1E3A1E];
    static readonly uint[] RemovedText = [0xD13438, 0xE88E8E];
    static readonly uint[] RemovedBackground = [0xFDE7E9, 0x3A1E1E];

    record RenderedResult(List<DiffPart> Parts, bool Dark);

    public override Element Render()
    {
        var (goalIndex, setGoalIndex) = UseState(0);
        var (showDiff, setShowDiff) = UseState(Goals.All[0].Diff);
        var (original, setOriginal) = UseState("");
        var (followUp, setFollowUp) = UseState("");
        var (result, setResult) = UseState("");
        var (history, setHistory) = UseState<IReadOnlyList<ChatMessage>>(Array.Empty<ChatMessage>());
        var (loading, setLoading) = UseState(false);
        var (followingUp, setFollowingUp) = UseState(false);
        var (error, setError) = UseState(false);
        var request = UseRef<CancellationTokenSource?>(null);
        bool dark = UseIsDarkTheme();

        Goal goal = Goals.All[goalIndex];
        bool hasResult = result != "";
        bool busy = loading || followingUp;
        bool diffShown = goal.Diff && showDiff && hasResult;

        void CancelRequest()
        {
            request.Current?.Cancel();
            request.Current = null;
            setLoading(false);
            setFollowingUp(false);
        }

        async void Send(IReadOnlyList<ChatMessage> messages)
        {
            var cancel = new CancellationTokenSource();
            request.Current = cancel;
            bool isFollowUp = messages.Count > 2;
            setError(false);
            if (isFollowUp)
            {
                setFollowingUp(true);
            }
            else
            {
                setLoading(true);
            }

            string reply = await ChatApi.SendAsync(messages, Props.Settings, cancel.Token);
            if (request.Current != cancel)
            {
                return;
            }
            request.Current = null;
            setLoading(false);
            setFollowingUp(false);

            if (reply != "")
            {
                setResult(reply);
                setHistory([.. messages, new ChatMessage("assistant", reply)]);
                if (isFollowUp)
                {
                    setFollowUp("");
                }
            }
            else
            {
                setError(true);
            }
        }

        void Proofread(string text)
        {
            if (text == "")
            {
                return;
            }
            CancelRequest();
            Send([new ChatMessage("system", goal.Prompt), new ChatMessage("user", Normalize(text))]);
        }

        void FollowUp()
        {
            if (followUp == "" || !hasResult || busy)
            {
                return;
            }
            Send([.. history, new ChatMessage("user", followUp)]);
        }

        void Clear()
        {
            CancelRequest();
            setOriginal("");
            setFollowUp("");
            setResult("");
            setHistory([]);
            setError(false);
        }

        UseEffect(() =>
        {
            if (Props.Capture is { } capture)
            {
                setOriginal(capture.Text);
                setFollowUp("");
                setResult("");
                setHistory([]);
                Proofread(capture.Text);
            }
        }, Props.Capture);

        string sent = history.Count > 1 ? history[1].Content : "";
        var resultParts = UseMemo(
            () => diffShown ? Diff.Words(sent, result) : [new DiffPart(Change.Same, result)],
            diffShown, sent, result);

        var copy = new Command
        {
            Label = "Copy Result",
            Execute = () =>
            {
                CopyText(result);
                Props.OnCopied();
            },
            CanExecute = result != "",
            Accelerator = Accelerator(VirtualKey.C, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu),
        };

        return VStack(16,
            Header("Goal",
                Button(Icon(FontIcon("\uE713", fontSize: 20)), Props.OnShowSettings)
                    .SubtleButton().Padding(6).ToolTip("Settings").AutomationName("Settings")),

            ComboBox(Goals.Titles, goalIndex, index =>
            {
                setGoalIndex(index);
                setShowDiff(Goals.All[index].Diff);
            }).HAlign(HorizontalAlignment.Stretch),

            VStack(8,
                Header("Original Text",
                    Button(HStack(4, Icon(FontIcon("\uE74D", fontSize: 14)), TextBlock("Clear")), Clear)
                        .SubtleButton().Padding(6, 3).FontSize(12).AutomationName("Clear")),
                TextBox(original, setOriginal)
                    .AcceptsReturn().TextWrapping().IsSpellCheckEnabled(false)
                    .Set(box => Microsoft.UI.Xaml.Controls.ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto))
                    .Height(120).AutomationName("Original Text")),

            Button(Label("\uE768", "Run Proofreading", loading), () => Proofread(original))
                .AccentButton().IsEnabled(original != "" && !busy).AutomationName("Run Proofreading"),

            VStack(8,
                Header("Result",
                    ToggleSwitch(showDiff, setShowDiff, "Show Diff", "Show Diff")
                        .MinWidth(0).Opacity(goal.Diff ? 1 : 0).IsEnabled(goal.Diff)).MinHeight(32),
                (RichEditBox() with { IsReadOnly = true, IsSpellCheckEnabled = false })
                    .TextWrapping()
                    .Set(box =>
                    {
                        Microsoft.UI.Xaml.Controls.ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
                        RenderResult(box, new RenderedResult(resultParts, dark));
                    })
                    .OnMount(control => ((RichEditBox)control).CopyingToClipboard += CopyVisibleSelection)
                    .Height(120)),

            hasResult
                ? FlexRow(
                    TextBox(followUp, setFollowUp, "Follow up...")
                        .OnKeyDown((_, args) =>
                        {
                            if (args.Key == VirtualKey.Enter)
                            {
                                FollowUp();
                            }
                        })
                        .IsEnabled(!busy).Flex(grow: 1, basis: 0).AutomationName("Follow up"),
                    Button(Label("\uE724", "Send", followingUp), FollowUp)
                        .IsEnabled(followUp != "" && !busy).AutomationName("Send")) with { ColumnGap = 8 }
                : null,

            Divider(),

            Button(Label("\uE8C8", "Copy Result")).Command(copy).HAlign(HorizontalAlignment.Right).AutomationName("Copy Result"),

            ContentDialog("Connection Failed", TextBlock("Could not get a response from the API.")) with
            {
                IsOpen = error,
                OnClosed = _ => setError(false),
            });
    }

    static string Normalize(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    static void CopyText(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
    }

    static void RenderResult(RichEditBox box, RenderedResult rendered)
    {
        if (Equals(box.Tag, rendered))
        {
            return;
        }
        box.Tag = rendered;

        string text = string.Concat(rendered.Parts.Select(part => part.Text));
        int theme = rendered.Dark ? 1 : 0;

        var document = box.Document;
        box.IsReadOnly = false;
        document.SetText(TextSetOptions.None, text);
        document.GetRange(0, text.Length).CharacterFormat = document.GetDefaultCharacterFormat();

        int position = 0;
        foreach (DiffPart part in rendered.Parts)
        {
            int end = position + part.Text.Length;
            if (part.Change != Change.Same)
            {
                bool added = part.Change == Change.Added;
                var format = document.GetRange(position, end).CharacterFormat;
                format.ForegroundColor = MakeColor(added ? AddedText[theme] : RemovedText[theme]);
                format.BackgroundColor = MakeColor(added ? AddedBackground[theme] : RemovedBackground[theme]);
                if (!added)
                {
                    format.Strikethrough = FormatEffect.On;
                }
            }
            position = end;
        }
        box.IsReadOnly = true;
    }

    static void CopyVisibleSelection(RichEditBox box, TextControlCopyingToClipboardEventArgs args)
    {
        if (box.Tag is not RenderedResult rendered)
        {
            return;
        }

        var selection = box.Document.Selection;
        int start = selection.StartPosition;
        int end = selection.EndPosition;

        var text = new System.Text.StringBuilder();
        int position = 0;
        foreach (DiffPart part in rendered.Parts)
        {
            int partEnd = position + part.Text.Length;
            int from = Math.Max(start, position);
            int to = Math.Min(end, partEnd);
            if (part.Change != Change.Removed && from < to)
            {
                text.Append(part.Text, from - position, to - from);
            }
            position = partEnd;
        }

        CopyText(text.ToString());
        args.Handled = true;
    }

    static Color MakeColor(uint rgb) => Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}
