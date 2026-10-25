using Windows.Win32;
using Windows.Win32.Foundation;

namespace ProofReader.Shell;

static class SingleInstance
{
    static Mutex? mutex;

    public static bool Acquire()
    {
        mutex = new Mutex(true, "ProofReaderSingleInstanceMutex", out bool createdNew);
        if (createdNew)
        {
            return true;
        }

        HWND existing = PInvoke.FindWindow(ShellWindow.ClassName, null);
        if (existing != HWND.Null)
        {
            PInvoke.AllowSetForegroundWindow(PInvoke.ASFW_ANY);
            PInvoke.PostMessage(existing, ShellWindow.ShowMessage, default, default);
        }
        return false;
    }
}
