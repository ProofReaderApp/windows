using System.Text;

using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.ApplicationModel.DataTransfer;
using Windows.System;

using ProofReader.Config;
using ProofReader.Services;

using static Microsoft.UI.Reactor.Factories;

namespace ProofReader.Views;

record ProofreadingProps(ApiSettings Settings, Action<bool> SetEditing);

class ProofreadingView : Component<ProofreadingProps>
{
    static Action<string>? onCapture;

    public static void Capture(string text) => onCapture?.Invoke(text);

    public override Element Render()
    {
        var (goalIndex, setGoalIndex) = UseState(0);
        var (showDiff, setShowDiff) = UseState(true);
        var (original, setOriginal) = UseState("");
        var (sent, setSent) = UseState("");
        var (followUp, setFollowUp) = UseState("");
        var (history, setHistory) = UseState(Array.Empty<ChatMessage>());
        var (busy, setBusy) = UseState(false);
        var (error, setError) = UseState("");
        var request = UseRef<CancellationTokenSource?>(null);
        var window = UseWindow();

        Goal goal = Goals.All[goalIndex];
        string result = history.Length > 0 ? history[^1].Content : "";
        bool hasResult = result != "";
        bool diffShown = goal.Diff && showDiff && hasResult;
        var parts = UseMemo(
            () => diffShown ? Diff.Words(sent, result) : [new DiffPart(Change.Same, result)],
            diffShown, sent, result);

        void CancelRequest()
        {
            request.Current?.Cancel();
            request.Current = null;
            setBusy(false);
        }

        async void Send(ChatMessage[] messages)
        {
            CancelRequest();
            var cancel = new CancellationTokenSource();
            request.Current = cancel;
            setBusy(true);
            setError("");

            ChatReply reply = await ChatApi.SendAsync(messages, Props.Settings, cancel.Token);
            if (request.Current != cancel)
            {
                return;
            }
            request.Current = null;
            setBusy(false);

            if (reply.Failed)
            {
                setError(reply.Error);
                return;
            }

            setHistory([.. messages, new ChatMessage("assistant", reply.Text)]);
            setFollowUp("");
        }

        void Proofread(string text)
        {
            CancelRequest();
            setOriginal(text);
            setSent(text);
            setFollowUp("");
            setHistory([]);
            setError("");

            if (text != "" && Props.Settings.IsComplete)
            {
                Send([new ChatMessage("system", goal.SystemPrompt), new ChatMessage("user", Goals.Wrap(text))]);
            }
        }

        void FollowUp()
        {
            if (followUp != "" && !busy)
            {
                Send([.. history, new ChatMessage("user", followUp)]);
            }
        }

        onCapture = text =>
        {
            Props.SetEditing(false);
            Proofread(text);
        };

        var copy = new Command
        {
            Label = Strings.Get("CopyResult"),
            Execute = () =>
            {
                CopyText(result);
                window?.Hide();
            },
            CanExecute = hasResult,
            Accelerator = Accelerator(VirtualKey.C, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift),
        };

        return VStack(16,
            Header(Strings.Get("Goal"),
                Button(Icon(FontIcon("\uE713", fontSize: 20)), () => Props.SetEditing(true))
                    .SubtleButton().Padding(6).ToolTip(Strings.Get("Settings")).AutomationName(Strings.Get("Settings"))),

            ComboBox(Goals.Titles, goalIndex, setGoalIndex)
                .HAlign(HorizontalAlignment.Stretch),

            VStack(8,
                Header(Strings.Get("OriginalText"),
                    Button(HStack(4, Icon(FontIcon("\uE74D", fontSize: 14)), TextBlock(Strings.Get("Clear"))), () => Proofread(""))
                        .SubtleButton().Padding(6, 3).FontSize(12).AutomationName(Strings.Get("Clear"))),
                TextBox(original, setOriginal)
                    .AcceptsReturn().TextWrapping()
                    .Height(120).AutomationName(Strings.Get("OriginalText"))),

            Button(Label("\uE768", Strings.Get("RunProofreading"), busy && !hasResult), () => Proofread(original))
                .AccentButton().IsEnabled(original != "" && !busy).AutomationName(Strings.Get("RunProofreading")),

            VStack(8,
                Header(Strings.Get("Result"),
                    ToggleSwitch(showDiff, setShowDiff, Strings.Get("ShowDiff"), Strings.Get("ShowDiff"))
                        .MinWidth(0).Opacity(goal.Diff ? 1 : 0).IsEnabled(goal.Diff)).MinHeight(32),
                (RichEditBox() with { IsReadOnly = true, IsSpellCheckEnabled = false })
                    .TextWrapping()
                    .Set(box => RenderResult(box, parts))
                    .OnMount(control => ((RichEditBox)control).CopyingToClipboard += CopyVisibleSelection)
                    .Height(120)),

            hasResult
                ? FlexRow(
                    TextBox(followUp, setFollowUp, Strings.Get("FollowUpPlaceholder"))
                        .OnKeyDown((_, args) =>
                        {
                            if (args.Key == VirtualKey.Enter)
                            {
                                FollowUp();
                            }
                        })
                        .IsEnabled(!busy).Flex(grow: 1, basis: 0).AutomationName(Strings.Get("FollowUp")),
                    Button(Label("\uE724", Strings.Get("Send"), busy), FollowUp)
                        .IsEnabled(followUp != "" && !busy).AutomationName(Strings.Get("Send"))) with { ColumnGap = 8 }
                : null,

            Border(Empty()).Height(1).Background(Theme.DividerStroke),

            Button(Label("\uE8C8", Strings.Get("CopyResult"))).Command(copy).HAlign(HorizontalAlignment.Right).AutomationName(Strings.Get("CopyResult")),

            ContentDialog(Strings.Get("ConnectionFailedTitle"), TextBlock($"{Strings.Get("ConnectionFailedMessage")}\n\n{error}").TextWrapping()) with
            {
                IsOpen = error != "",
                OnClosed = _ => setError(""),
            });
    }

    static Element Header(string title, Element right) =>
        Grid([GridSize.Star()], [GridSize.Auto],
            TextBlock(title).SemiBold().VAlign(VerticalAlignment.Center),
            right.HAlign(HorizontalAlignment.Right).VAlign(VerticalAlignment.Center));

    static Element Label(string glyph, string text, bool busy = false) =>
        HStack(8,
            busy ? ProgressRing().IsActive().Size(16, 16) : Icon(FontIcon(glyph, fontSize: 16)),
            TextBlock(text));

    static void RenderResult(RichEditBox box, List<DiffPart> parts)
    {
        if (box.Tag == parts)
        {
            return;
        }
        box.Tag = parts;

        string text = string.Concat(parts.Select(part => part.Text));

        var document = box.Document;
        box.IsReadOnly = false;
        document.SetText(TextSetOptions.None, text);
        document.GetRange(0, text.Length).CharacterFormat = document.GetDefaultCharacterFormat();

        int position = 0;
        foreach (DiffPart part in parts)
        {
            int end = position + part.Text.Length;
            if (part.Change == Change.Added)
            {
                document.GetRange(position, end).CharacterFormat.ForegroundColor = Colors.MediumSeaGreen;
            }
            else if (part.Change == Change.Removed)
            {
                var format = document.GetRange(position, end).CharacterFormat;
                format.ForegroundColor = Colors.IndianRed;
                format.Strikethrough = FormatEffect.On;
            }
            position = end;
        }
        box.IsReadOnly = true;
    }

    static void CopyVisibleSelection(RichEditBox box, TextControlCopyingToClipboardEventArgs args)
    {
        if (box.Tag is not List<DiffPart> parts)
        {
            return;
        }

        var selection = box.Document.Selection;
        int start = selection.StartPosition;
        int end = selection.EndPosition;
        if (start >= end)
        {
            return;
        }

        var text = new StringBuilder();
        int position = 0;
        foreach (DiffPart part in parts)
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

    static void CopyText(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
    }
}
