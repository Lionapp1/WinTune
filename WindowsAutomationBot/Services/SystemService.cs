using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WindowsAutomationBot.Services;

/// <summary>Windows kişiselleştirme: duvar kağıdı, tema, vurgu rengi, görev çubuğu, başlangıç.</summary>
public static class SystemService
{
    private const int SPI_SETDESKWALLPAPER = 0x0014;
    private const int SPIF_UPDATEINIFILE = 0x01;
    private const int SPIF_SENDCHANGE = 0x02;
    private const uint WM_SETTINGCHANGE = 0x001A;
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;

    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "WindowsAutomationBot";

    // ---------- Duvar kağıdı ----------

    public static void SetWallpaper(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full))
            throw new FileNotFoundException("Duvar kağıdı dosyası bulunamadı.", full);

        if (!SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, full, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
            throw new InvalidOperationException("Duvar kağıdı değiştirilemedi.");
    }

    // ---------- Tema ----------

    public static bool IsDarkTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
    }

    public static void SetTheme(bool dark)
    {
        using var key = Registry.CurrentUser.CreateSubKey(PersonalizeKey)
                        ?? throw new InvalidOperationException("Tema ayarlarına erişilemedi.");
        key.SetValue("AppsUseLightTheme", dark ? 0 : 1, RegistryValueKind.DWord);
        key.SetValue("SystemUsesLightTheme", dark ? 0 : 1, RegistryValueKind.DWord);
        BroadcastSettingChange("ImmersiveColorSet");
    }

    // ---------- Vurgu rengi ----------

    public static void SetAccent(uint rgb)
    {
        var r = (rgb >> 16) & 0xFF;
        var g = (rgb >> 8) & 0xFF;
        var b = rgb & 0xFF;
        var colorref = (uint)((b << 16) | (g << 8) | r); // 0x00BBGGRR

        using (var dwm = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM", writable: true))
        {
            dwm?.SetValue("AccentColor", unchecked((int)(0xFF000000 | colorref)), RegistryValueKind.DWord);
            dwm?.SetValue("ColorizationColor", unchecked((int)(0xC4000000 | colorref)), RegistryValueKind.DWord);
        }

        using (var accent = Registry.CurrentUser.OpenSubKey(
                   @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", writable: true))
        {
            accent?.SetValue("AccentColorMenu", unchecked((int)(0xFF000000 | colorref)), RegistryValueKind.DWord);
            accent?.SetValue("StartColorMenu", unchecked((int)(0xFF000000 | colorref)), RegistryValueKind.DWord);
        }

        BroadcastSettingChange("ImmersiveColorSet");
    }

    // ---------- Görev çubuğu (dock) ----------

    public static bool IsTaskbarVisible()
    {
        var hwnd = FindWindow("Shell_TrayWnd", null);
        return hwnd != IntPtr.Zero && IsWindowVisible(hwnd);
    }

    public static bool SetTaskbarVisible(bool visible)
    {
        var hwnd = FindWindow("Shell_TrayWnd", null);
        if (hwnd == IntPtr.Zero)
            return false;

        ShowWindow(hwnd, visible ? SW_SHOW : SW_HIDE);

        // İkincil monitörlerdeki görev çubukları.
        var secondary = IntPtr.Zero;
        while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            ShowWindow(secondary, visible ? SW_SHOW : SW_HIDE);

        return true;
    }

    // ---------- Başlangıçta çalıştırma ----------

    public static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValueName) is not null;
    }

    public static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey)
                        ?? throw new InvalidOperationException("Başlangıç ayarlarına erişilemedi.");

        if (enabled)
        {
            var exe = Environment.ProcessPath
                      ?? Path.Combine(AppContext.BaseDirectory, "WindowsAutomationBot.exe");
            key.SetValue(RunValueName, $"\"{exe}\"");
        }
        else
        {
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }
    }

    // ---------- Yardımcılar ----------

    private static void BroadcastSettingChange(string area)
    {
        SendMessageTimeout(new IntPtr(0xffff), WM_SETTINGCHANGE, UIntPtr.Zero, area, SMTO_ABORTIFHUNG, 1000, out _);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(int uiAction, int uiParam, string pvParam, int fWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, UIntPtr wParam, string lParam,
        uint flags, uint timeout, out UIntPtr result);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string? lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);
}
