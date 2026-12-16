using System.Runtime.InteropServices;
using System.Text;

namespace WindowsAutomationBot.Services;

public static class WindowService
{
    private const int SW_RESTORE = 9;

    /// <summary>Bot penceresi dışındaki son aktif pencere.</summary>
    public static IntPtr LastExternalWindow { get; private set; }

    public static void RememberForegroundIfExternal(IntPtr ownWindow)
    {
        var hwnd = GetForegroundWindow();
        if (hwnd != IntPtr.Zero && hwnd != ownWindow)
            LastExternalWindow = hwnd;
    }

    public static bool IsWindowAlive(IntPtr hwnd) => hwnd != IntPtr.Zero && IsWindow(hwnd);

    public static string GetWindowTitle(IntPtr hwnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static bool BringToFront(IntPtr hwnd)
    {
        if (IsIconic(hwnd))
            ShowWindow(hwnd, SW_RESTORE);
        return SetForegroundWindow(hwnd);
    }

    public static IntPtr FindVisibleWindow(string titlePart, IntPtr exclude = default)
    {
        var found = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd) || hwnd == exclude)
                return true;
            var title = GetWindowTitle(hwnd);
            if (title.Length == 0 || !title.Contains(titlePart, StringComparison.OrdinalIgnoreCase))
                return true;
            found = hwnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
}
