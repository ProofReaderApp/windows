using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;

using static Microsoft.UI.Reactor.Factories;

namespace ProofReader.Views;

static class Ui
{
    public static Element Header(string title, Element right) =>
        Grid([GridSize.Star()], [GridSize.Auto],
            TextBlock(title).SemiBold().VAlign(VerticalAlignment.Center),
            right.HAlign(HorizontalAlignment.Right).VAlign(VerticalAlignment.Center));

    public static Element Label(string glyph, string text, bool busy = false) =>
        HStack(8,
            busy ? ProgressRing().IsActive().Size(16, 16) : Icon(FontIcon(glyph, fontSize: 16)),
            TextBlock(text));

    public static Element Divider() => Border(Empty()).Height(1).Background(Theme.DividerStroke);
}
