using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Accessibility;

namespace ProofReader.Shell;

static unsafe class SelectedText
{
    public static string Get()
    {
        const int retries = 3;
        string result = TryGet();
        for (int i = 0; i < retries && result == ""; i++)
        {
            Thread.Sleep(100);
            result = TryGet();
        }
        return result;
    }

    static string TryGet()
    {
        IUIAutomation* automation = null;
        IUIAutomationElement* focused = null;
        IUIAutomationTextPattern* pattern = null;
        IUIAutomationTextRangeArray* selection = null;
        IUIAutomationTextRange* range = null;
        BSTR text = default;
        try
        {
            if (PInvoke.CoCreateInstance(typeof(CUIAutomation).GUID, null, CLSCTX.CLSCTX_INPROC_SERVER, out automation).Failed ||
                (focused = automation->GetFocusedElement()) == null)
            {
                return "";
            }

            Guid patternId = IUIAutomationTextPattern.IID_Guid;
            pattern = (IUIAutomationTextPattern*)focused->GetCurrentPatternAs(UIA_PATTERN_ID.UIA_TextPatternId, &patternId);
            if (pattern == null ||
                (selection = pattern->GetSelection()) == null || selection->Length == 0 ||
                (range = selection->GetElement(0)) == null)
            {
                return "";
            }

            text = range->GetText(-1);
            return text.AsSpan().ToString();
        }
        catch (COMException)
        {
            return "";
        }
        finally
        {
            PInvoke.SysFreeString(text);
            if (range != null) range->Release();
            if (selection != null) selection->Release();
            if (pattern != null) pattern->Release();
            if (focused != null) focused->Release();
            if (automation != null) automation->Release();
        }
    }
}
