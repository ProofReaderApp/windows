using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

using Microsoft.UI.Reactor;

using ProofReader.Services;

namespace ProofReader.Shell;

static unsafe class ShellWindow
{
    public const string ClassName = "ProofReaderTrayWindow";
    public const uint ShowMessage = PInvoke.WM_USER + 2;

    const int MenuShow = 1;
    const int MenuExit = 2;

    static HWND hwnd;
    static Action? onShow;
    static Action? onHotkey;
    static Action? onExit;

    public static void Create(Action show, Action hotkey, Action exit)
    {
        onShow = show;
        onHotkey = hotkey;
        onExit = exit;

        HINSTANCE instance = (HINSTANCE)PInvoke.GetModuleHandle((PCWSTR)null).Value;
        fixed (char* className = ClassName)
        {
            var windowClass = new WNDCLASSW
            {
                lpfnWndProc = &WindowProc,
                hInstance = instance,
                lpszClassName = className,
            };
            PInvoke.RegisterClass(&windowClass);
            hwnd = PInvoke.CreateWindowEx(0, className, className, 0, 0, 0, 0, 0, HWND.Null, HMENU.Null, instance, null);
        }

        if (!PInvoke.RegisterHotKey(hwnd, 1, HOT_KEY_MODIFIERS.MOD_CONTROL | HOT_KEY_MODIFIERS.MOD_SHIFT | HOT_KEY_MODIFIERS.MOD_NOREPEAT, 'P'))
        {
            ShowHotkeyWarning();
        }
    }

    static void ShowHotkeyWarning()
    {
        try
        {
            XmlDocument toast = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
            XmlNodeList lines = toast.GetElementsByTagName("text");
            lines[0].AppendChild(toast.CreateTextNode(Strings.Get("HotkeyUnavailableTitle")));
            lines[1].AppendChild(toast.CreateTextNode(Strings.Get("HotkeyUnavailableMessage")));
            ToastNotificationManager.CreateToastNotifier().Show(new ToastNotification(toast));
        }
        catch (Exception)
        {
            // Notifications can be turned off; the app still works from the tray icon.
        }
    }

    public static void ShowMenu()
    {
        PInvoke.GetCursorPos(out var cursor);

        HMENU menu = PInvoke.CreatePopupMenu();
        fixed (char* show = Strings.Get("TrayShow"))
        fixed (char* exit = Strings.Get("TrayExit"))
        {
            PInvoke.AppendMenu(menu, MENU_ITEM_FLAGS.MF_STRING, MenuShow, show);
            PInvoke.AppendMenu(menu, MENU_ITEM_FLAGS.MF_SEPARATOR, 0, null);
            PInvoke.AppendMenu(menu, MENU_ITEM_FLAGS.MF_STRING, MenuExit, exit);
        }

        PInvoke.SetForegroundWindow(hwnd);
        int command = PInvoke.TrackPopupMenu(menu, TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD | TRACK_POPUP_MENU_FLAGS.TPM_NONOTIFY, cursor.X, cursor.Y, 0, hwnd, null);
        PInvoke.DestroyMenu(menu);

        if (command == MenuShow)
        {
            onShow?.Invoke();
        }
        else if (command == MenuExit)
        {
            onExit?.Invoke();
        }
    }

    static void Post(Action? action)
    {
        if (action != null)
        {
            ReactorApp.UIDispatcher?.TryEnqueue(() => action());
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    static LRESULT WindowProc(HWND window, uint message, WPARAM wParam, LPARAM lParam)
    {
        switch (message)
        {
            case PInvoke.WM_HOTKEY:
                Post(onHotkey);
                return default;

            case ShowMessage:
                Post(onShow);
                return default;

            case PInvoke.WM_CLOSE:
                Post(onExit);
                return default;
        }
        return PInvoke.DefWindowProc(window, message, wParam, lParam);
    }
}
