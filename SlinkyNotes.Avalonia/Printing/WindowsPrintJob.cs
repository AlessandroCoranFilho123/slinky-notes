using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace SlinkyNotes;

/// <summary>
/// Windows printing: PrintDlgExW for the native print dialog and GDI for the
/// page rendering. The app's orientation choice is applied on top of the driver
/// DEVMODE (ResetDC) before paginating; margins and scale go through the shared
/// PrintPagination.
/// </summary>
internal static class WindowsPrintJob
{
    private const uint PD_NOSELECTION = 0x00000004;
    private const uint PD_NOPAGENUMS = 0x00000008;
    private const uint PD_RETURNDC = 0x00000100;
    private const uint PD_USEDEVMODECOPIESANDCOLLATE = 0x00040000;
    private const uint PD_NOCURRENTPAGE = 0x00800000;

    private const uint PD_RESULT_PRINT = 1;
    private const uint START_PAGE_GENERAL = 0xFFFFFFFF;
    private const uint MAX_PAGE_NUMBER = 0xFFFF;

    private const int DM_ORIENTATION = 0x00000001;
    private const short DMORIENT_PORTRAIT = 1;
    private const short DMORIENT_LANDSCAPE = 2;

    private const int HORZRES = 8;
    private const int VERTRES = 10;
    private const int LOGPIXELSX = 88;
    private const int LOGPIXELSY = 90;

    private const int TRANSPARENT = 1;
    private const uint FW_NORMAL = 400;
    private const uint FIXED_PITCH_FF_MODERN = 0x31;
    private const int MM_TEXT = 1;

    public static PrintOutcome Print(Window owner, string title, string text, PrintSettings settings)
    {
        var dialog = new PRINTDLGEX
        {
            lStructSize = Marshal.SizeOf<PRINTDLGEX>(),
            hwndOwner = owner.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero,
            Flags = PD_RETURNDC | PD_NOSELECTION | PD_NOPAGENUMS | PD_USEDEVMODECOPIESANDCOLLATE | PD_NOCURRENTPAGE,
            nCopies = 1,
            nMinPage = 1,
            nMaxPage = MAX_PAGE_NUMBER,
            // PrintDlgEx rejects nMaxPage=int.MaxValue/nStartPage=0 with E_INVALIDARG.
            nStartPage = START_PAGE_GENERAL,
        };

        var hr = PrintDlgExW(ref dialog);
        if (hr != 0)
        {
            return PrintOutcome.Failed;
        }

        if (dialog.dwResultAction != PD_RESULT_PRINT)
        {
            FreeDialogHandles(ref dialog);
            return PrintOutcome.Cancelled;
        }

        var hdc = dialog.hDC;
        if (hdc == IntPtr.Zero)
        {
            FreeDialogHandles(ref dialog);
            return PrintOutcome.Failed;
        }

        try
        {
            if (dialog.hDevMode != IntPtr.Zero)
            {
                var devMode = GlobalLock(dialog.hDevMode);
                if (devMode != IntPtr.Zero)
                {
                    try
                    {
                        hdc = ApplyOrientation(hdc, devMode, settings.Landscape);
                    }
                    finally
                    {
                        GlobalUnlock(dialog.hDevMode);
                    }
                }
            }

            return Render(hdc, title, text, settings);
        }
        finally
        {
            if (hdc != IntPtr.Zero && hdc != dialog.hDC)
            {
                DeleteDC(hdc);
            }

            FreeDialogHandles(ref dialog);
        }
    }

    private static void FreeDialogHandles(ref PRINTDLGEX dialog)
    {
        if (dialog.hDC != IntPtr.Zero)
        {
            DeleteDC(dialog.hDC);
            dialog.hDC = IntPtr.Zero;
        }

        if (dialog.hDevMode != IntPtr.Zero)
        {
            GlobalFree(dialog.hDevMode);
            dialog.hDevMode = IntPtr.Zero;
        }

        if (dialog.hDevNames != IntPtr.Zero)
        {
            GlobalFree(dialog.hDevNames);
            dialog.hDevNames = IntPtr.Zero;
        }
    }

    /// <summary>Copies the driver DEVMODE, forces dmOrientation and resets the printer DC.</summary>
    private static IntPtr ApplyOrientation(IntPtr hdc, IntPtr hDevMode, bool landscape)
    {
        // DEVMODEW: dmDeviceName[32] (64 bytes), dmSpecVersion, dmDriverVersion,
        // dmSize, dmDriverExtra (64..71), dmFields (72..75), dmOrientation (76..77).
        const int fieldsOffset = 72;
        const int orientationOffset = 76;

        var dmSize = (int)Marshal.ReadInt16(hDevMode, 68);
        var dmDriverExtra = (int)Marshal.ReadInt16(hDevMode, 70);
        var totalSize = dmSize + dmDriverExtra;
        if (dmSize <= 0 || totalSize <= 0)
        {
            return hdc;
        }

        var buffer = Marshal.AllocHGlobal(totalSize);
        try
        {
            CopyMemory(buffer, hDevMode, (UIntPtr)totalSize);
            var fields = (uint)Marshal.ReadInt32(buffer, fieldsOffset) | DM_ORIENTATION;
            Marshal.WriteInt32(buffer, fieldsOffset, unchecked((int)fields));
            Marshal.WriteInt16(buffer, orientationOffset, landscape ? DMORIENT_LANDSCAPE : DMORIENT_PORTRAIT);

            var reset = ResetDCW(hdc, buffer);
            return reset != IntPtr.Zero ? reset : hdc;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static PrintOutcome Render(IntPtr hdc, string title, string text, PrintSettings settings)
    {
        SetMapMode(hdc, MM_TEXT);

        var dpiX = Math.Max(1, GetDeviceCaps(hdc, LOGPIXELSX));
        var dpiY = Math.Max(1, GetDeviceCaps(hdc, LOGPIXELSY));
        var pageWidth = GetDeviceCaps(hdc, HORZRES) * 96.0 / dpiX;
        var pageHeight = GetDeviceCaps(hdc, VERTRES) * 96.0 / dpiY;
        if (pageWidth <= 0 || pageHeight <= 0)
        {
            return PrintOutcome.Failed;
        }

        var pages = PrintPagination.Paginate(text, pageWidth, pageHeight, settings.MarginInches, settings.ScalePercent);
        if (pages.Count == 0)
        {
            return PrintOutcome.Failed;
        }

        var docInfo = new DOCINFOW
        {
            cbSize = Marshal.SizeOf<DOCINFOW>(),
            lpszDocName = title,
        };

        if (StartDocW(hdc, ref docInfo) <= 0)
        {
            return PrintOutcome.Failed;
        }

        IntPtr font = IntPtr.Zero;
        IntPtr previousFont = IntPtr.Zero;
        try
        {
            SetBkMode(hdc, TRANSPARENT);
            SetTextColor(hdc, 0);
            var marginLeft = (int)Math.Round(Math.Max(0, settings.MarginInches) * dpiX);
            var marginTop = (int)Math.Round(Math.Max(0, settings.MarginInches) * dpiY);

            foreach (var page in pages)
            {
                var emHeight = Math.Max(1, (int)Math.Round(page.FontSize * dpiY / 96.0));
                var lineHeight = Math.Max(1, (int)Math.Round(page.FontSize * 1.3 * dpiY / 96.0));
                if (font != IntPtr.Zero)
                {
                    if (previousFont != IntPtr.Zero)
                    {
                        SelectObject(hdc, previousFont);
                    }

                    DeleteObject(font);
                }

                font = CreateFontW(
                    -emHeight, 0, 0, 0, (int)FW_NORMAL, 0, 0, 0,
                    1 /* DEFAULT_CHARSET */, 0, 0, 0, FIXED_PITCH_FF_MODERN, "Consolas");
                if (font != IntPtr.Zero)
                {
                    previousFont = SelectObject(hdc, font);
                }

                if (StartPage(hdc) <= 0)
                {
                    AbortDoc(hdc);
                    return PrintOutcome.Failed;
                }

                var y = marginTop;
                foreach (var line in page.Lines)
                {
                    if (line.Length > 0)
                    {
                        TextOutW(hdc, marginLeft, y, line, line.Length);
                    }

                    y += lineHeight;
                }

                if (EndPage(hdc) <= 0)
                {
                    AbortDoc(hdc);
                    return PrintOutcome.Failed;
                }
            }

            return EndDoc(hdc) > 0 ? PrintOutcome.Printed : PrintOutcome.Failed;
        }
        finally
        {
            if (previousFont != IntPtr.Zero && font != IntPtr.Zero)
            {
                SelectObject(hdc, previousFont);
            }

            if (font != IntPtr.Zero)
            {
                DeleteObject(font);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PRINTDLGEX
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hDevMode;
        public IntPtr hDevNames;
        public IntPtr hDC;
        public uint Flags;
        public uint Flags2;
        public uint ExclusionFlags;
        public uint nPageRanges;
        public uint nMaxPageRanges;
        public IntPtr lpPageRanges;
        public uint nMinPage;
        public uint nMaxPage;
        public uint nCopies;
        public IntPtr hInstance;
        public IntPtr lpPrintTemplateName;
        public IntPtr lpCallback;
        public uint nPropertyPages;
        public IntPtr lphPropertyPages;
        public uint nStartPage;
        public uint dwResultAction;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DOCINFOW
    {
        public int cbSize;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? lpszDocName;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? lpszOutput;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? lpszDatatype;
        public uint fwType;
    }

    [DllImport("comdlg32.dll", EntryPoint = "PrintDlgExW", CharSet = CharSet.Unicode)]
    private static extern int PrintDlgExW(ref PRINTDLGEX lppd);

    [DllImport("kernel32.dll", EntryPoint = "GlobalFree")]
    private static extern IntPtr GlobalFree(IntPtr hMem);

    [DllImport("kernel32.dll", EntryPoint = "GlobalLock")]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", EntryPoint = "GlobalUnlock")]
    private static extern bool GlobalUnlock(IntPtr hMem);

    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")]
    private static extern void CopyMemory(IntPtr destination, IntPtr source, UIntPtr length);

    [DllImport("gdi32.dll", EntryPoint = "ResetDCW", CharSet = CharSet.Unicode)]
    private static extern IntPtr ResetDCW(IntPtr hdc, IntPtr lpDevMode);

    [DllImport("gdi32.dll", EntryPoint = "DeleteDC")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll", EntryPoint = "SetMapMode")]
    private static extern int SetMapMode(IntPtr hdc, int mode);

    [DllImport("gdi32.dll", EntryPoint = "GetDeviceCaps")]
    private static extern int GetDeviceCaps(IntPtr hdc, int index);

    [DllImport("gdi32.dll", EntryPoint = "StartDocW", CharSet = CharSet.Unicode)]
    private static extern int StartDocW(IntPtr hdc, ref DOCINFOW lpdi);

    [DllImport("gdi32.dll", EntryPoint = "EndDoc")]
    private static extern int EndDoc(IntPtr hdc);

    [DllImport("gdi32.dll", EntryPoint = "AbortDoc")]
    private static extern int AbortDoc(IntPtr hdc);

    [DllImport("gdi32.dll", EntryPoint = "StartPage")]
    private static extern int StartPage(IntPtr hdc);

    [DllImport("gdi32.dll", EntryPoint = "EndPage")]
    private static extern int EndPage(IntPtr hdc);

    [DllImport("gdi32.dll", EntryPoint = "SetBkMode")]
    private static extern int SetBkMode(IntPtr hdc, int mode);

    [DllImport("gdi32.dll", EntryPoint = "SetTextColor")]
    private static extern uint SetTextColor(IntPtr hdc, uint color);

    [DllImport("gdi32.dll", EntryPoint = "CreateFontW", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFontW(
        int cHeight, int cWidth, int cEscapement, int cOrientation, int cWeight,
        uint bItalic, uint bUnderline, uint bStrikeOut, uint iCharSet,
        uint iOutPrecision, uint iClipPrecision, uint iQuality,
        uint iPitchAndFamily, string pszFaceName);

    [DllImport("gdi32.dll", EntryPoint = "SelectObject")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [DllImport("gdi32.dll", EntryPoint = "DeleteObject")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll", EntryPoint = "TextOutW", CharSet = CharSet.Unicode)]
    private static extern bool TextOutW(IntPtr hdc, int x, int y, string lpString, int cchString);
}
