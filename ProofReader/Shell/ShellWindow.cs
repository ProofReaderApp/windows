using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.LibraryLoader;
using Windows.Win32.System.Registry;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

using Microsoft.UI.Reactor;

namespace ProofReader.Shell;

static unsafe class ShellWindow
{
    public const string ClassName = "ProofReaderTrayWindow";
    public const uint ShowMessage = PInvoke.WM_USER + 2;

    const int HotkeyId = 1;
    const int MenuShow = 1;
    const int MenuExit = 2;

    static HWND hwnd;
    static Action onShow = () => { };
    static Action onHotkey = () => { };
    static Action onExit = () => { };

    public static void Create(Action show, Action hotkey, Action exit)
    {
        onShow = show;
        onHotkey = hotkey;
        onExit = exit;
        ApplyMenuTheme();

        HINSTANCE instance = (HINSTANCE)PInvoke.GetModuleHandle((char*)null).Value;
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

        PInvoke.RegisterHotKey(hwnd, HotkeyId, HOT_KEY_MODIFIERS.MOD_CONTROL | HOT_KEY_MODIFIERS.MOD_ALT | HOT_KEY_MODIFIERS.MOD_NOREPEAT, 'P');
    }

    public static void ShowMenu()
    {
        PInvoke.GetCursorPos(out var cursor);

        HMENU menu = PInvoke.CreatePopupMenu();
        fixed (char* show = "Show")
        fixed (char* exit = "Exit")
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
            onShow();
        }
        else if (command == MenuExit)
        {
            onExit();
        }
    }

    static void Post(Action action) => ReactorApp.UIDispatcher?.TryEnqueue(() => action());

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

            case PInvoke.WM_SETTINGCHANGE:
                if (lParam != 0 && new string((char*)lParam.Value) == "ImmersiveColorSet")
                {
                    ApplyMenuTheme();
                }
                return default;

            case PInvoke.WM_CLOSE:
                Post(onExit);
                return default;
        }
        return PInvoke.DefWindowProc(window, message, wParam, lParam);
    }

    static void ApplyMenuTheme()
    {
        HMODULE uxtheme;
        fixed (char* name = "uxtheme.dll")
        {
            uxtheme = PInvoke.LoadLibraryEx(name, HANDLE.Null, LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_SEARCH_SYSTEM32);
        }
        var setPreferredAppMode = (delegate* unmanaged[Stdcall]<int, int>)PInvoke.GetProcAddress(uxtheme, (PCSTR)(byte*)135).Value;
        var flushMenuThemes = (delegate* unmanaged[Stdcall]<void>)PInvoke.GetProcAddress(uxtheme, (PCSTR)(byte*)136).Value;
        if (setPreferredAppMode == null || flushMenuThemes == null)
        {
            return;
        }

        uint lightTheme = 1;
        uint size = sizeof(uint);
        fixed (char* key = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
        fixed (char* value = "AppsUseLightTheme")
        {
            PInvoke.RegGetValue(HKEY.HKEY_CURRENT_USER, key, value, REG_ROUTINE_FLAGS.RRF_RT_REG_DWORD, null, &lightTheme, &size);
        }
        setPreferredAppMode(lightTheme != 0 ? 0 : 2); // 0 = default, 2 = force dark
        flushMenuThemes();
    }
}
