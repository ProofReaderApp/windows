using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Accessibility;

namespace ProofReader.Shell;

static unsafe class SelectedText
{
    public static string Get()
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (attempt > 0)
            {
                Thread.Sleep(100);
            }

            string text = TryGet();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }
        return "";
    }

    static string TryGet()
    {
        IUIAutomation* automation = null;
        IUIAutomationElement* focused = null;
        IUIAutomationCondition* condition = null;
        IUIAutomationElement* child = null;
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

            pattern = GetTextPattern(focused);
            if (pattern == null)
            {
                VARIANT trueValue = default;
                trueValue.Anonymous.Anonymous.vt = VARENUM.VT_BOOL;
                trueValue.Anonymous.Anonymous.Anonymous.boolVal = VARIANT_BOOL.VARIANT_TRUE;
                condition = automation->CreatePropertyCondition(UIA_PROPERTY_ID.UIA_IsTextPatternAvailablePropertyId, trueValue);
                child = focused->FindFirst(TreeScope.TreeScope_Descendants, condition);
                if (child != null)
                {
                    pattern = GetTextPattern(child);
                }
            }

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
            if (child != null) child->Release();
            if (condition != null) condition->Release();
            if (focused != null) focused->Release();
            if (automation != null) automation->Release();
        }
    }

    static IUIAutomationTextPattern* GetTextPattern(IUIAutomationElement* element)
    {
        Guid patternId = IUIAutomationTextPattern.IID_Guid;
        return (IUIAutomationTextPattern*)element->GetCurrentPatternAs(UIA_PATTERN_ID.UIA_TextPatternId, &patternId);
    }
}
