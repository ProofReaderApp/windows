using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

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
    Application.Current.Resources.MergedDictionaries.Add(
        new ResourceDictionary { Source = new Uri("ms-appx:///Theme.xaml") });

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
