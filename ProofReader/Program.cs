using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

using Windows.UI;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

using ProofReader.Shell;
using ProofReader.Views;

using Mutex mutex = new(true, "ProofReaderSingleInstanceMutex", out bool createdNew);
if (!createdNew)
{
    HWND existing = PInvoke.FindWindow(ShellWindow.ClassName, null);
    if (existing != HWND.Null)
    {
        PInvoke.AllowSetForegroundWindow(PInvoke.ASFW_ANY);
        PInvoke.PostMessage(existing, ShellWindow.ShowMessage, default, default);
    }
    return;
}

ReactorApp.ShutdownPolicy = ShutdownPolicy.Explicit;

ReactorApp.Run(_ =>
{
    ApplyAccentColor();

    bool autostart = args.Contains("--autostart");
    string icon = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");

    var window = ReactorApp.OpenWindow(new WindowSpec
    {
        Title = "ProofReader",
        Icon = WindowIcon.FromPath(icon),
        Backdrop = BackdropChoice.Of(BackdropKind.Mica),
        ResizeMode = WindowResizeMode.NoResize,
        IsMaximizable = false,
        IsMinimizable = false,
        SizeToContent = WindowSizeToContent.WidthAndHeight,
        ActivateOnOpen = !autostart,
    }, () => new MainView());
    window.AppWindow.TitleBar.PreferredTheme = TitleBarTheme.UseDefaultAppMode;

    window.Closing += (_, closing) =>
    {
        if (closing.Reason == WindowCloseReason.UserClosed)
        {
            closing.Cancel = true;
            window.Hide();
        }
    };

    void Show()
    {
        window.Activate();
        PInvoke.SetForegroundWindow(new(Win32Interop.GetWindowFromWindowId(window.AppWindow.Id)));
    }

    var tray = ReactorApp.OpenTrayIcon(new TrayIconSpec(WindowIcon.FromPath(icon), "ProofReader"));
    tray.Click += (_, _) => Show();
    tray.RightClick += (_, _) => ShellWindow.ShowMenu();

    ShellWindow.Create(
        show: Show,
        hotkey: () =>
        {
            string text = SelectedText.Get();
            if (text == "")
            {
                PInvoke.MessageBeep(MESSAGEBOX_STYLE.MB_ICONWARNING);
                return;
            }
            ProofreadingView.Capture(text);
            Show();
        },
        exit: () =>
        {
            tray.Close();
            ReactorApp.Exit();
        });
});

static void ApplyAccentColor()
{
    var resources = new ResourceDictionary();
    resources.MergedDictionaries.Add(Application.Current.Resources);
    resources["SystemAccentColor"] = Color.FromArgb(255, 0x52, 0x80, 0x61);
    resources["SystemAccentColorDark1"] = Color.FromArgb(255, 0x40, 0x73, 0x51);
    resources["SystemAccentColorDark2"] = Color.FromArgb(255, 0x2D, 0x66, 0x42);
    resources["SystemAccentColorDark3"] = Color.FromArgb(255, 0x1F, 0x59, 0x36);
    resources["SystemAccentColorLight1"] = Color.FromArgb(255, 0x52, 0x80, 0x61);
    resources["SystemAccentColorLight2"] = Color.FromArgb(255, 0x64, 0x8D, 0x71);
    resources["SystemAccentColorLight3"] = Color.FromArgb(255, 0x77, 0x9B, 0x81);
    Application.Current.Resources = resources;
}
