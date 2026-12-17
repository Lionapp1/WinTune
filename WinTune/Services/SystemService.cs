using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace WinTune.Services;

/// <summary>Windows kişiselleştirme: duvar kağıdı, tema, vurgu rengi, görev çubuğu, başlangıç.</summary>
public static class SystemService
{
    private const int SPI_SETDESKWALLPAPER = 0x0014;
    private const int SPI_GETDESKWALLPAPER = 0x0073;
    private const int SPIF_UPDATEINIFILE = 0x01;
    private const int SPIF_SENDCHANGE = 0x02;
    private const uint WM_SETTINGCHANGE = 0x001A;
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;

    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "WinTune";
    // Eski sürümlerden kalan registry kaydını temizlemek için (geriye dönük uyumluluk).
    private const string LegacyRunValueName = "WindowsAutomationBot";

    public static bool IsWindows11 => Environment.OSVersion.Version.Build >= 22000;

    // ---------- Duvar kağıdı ----------

    public static void SetWallpaper(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full))
            throw new FileNotFoundException("Duvar kağıdı dosyası bulunamadı.", full);

        if (!SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, full, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
            throw new InvalidOperationException("Duvar kağıdı değiştirilemedi.");
    }

    public static string GetWallpaper()
    {
        var buffer = new StringBuilder(1024);
        SystemParametersInfo(SPI_GETDESKWALLPAPER, buffer.Capacity, buffer, 0);
        return buffer.ToString();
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

    private const string StuckRectsKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StuckRects3";

    /// <summary>Görev çubuğu otomatik gizleme açık mı? (Settings[8] bayrak biti)</summary>
    public static bool IsTaskbarAutoHide()
    {
        using var key = Registry.CurrentUser.OpenSubKey(StuckRectsKey);
        return key?.GetValue("Settings") is byte[] settings
               && settings.Length > 8
               && (settings[8] & 1) == 1;
    }

    /// <summary>Otomatik gizlemeyi ayarlar. Etkili olması için Explorer yeniden başlatılmalı.</summary>
    public static bool SetTaskbarAutoHide(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(StuckRectsKey, writable: true);
        if (key?.GetValue("Settings") is not byte[] settings || settings.Length <= 8)
            return false;

        settings[8] = (byte)(enabled ? settings[8] | 1 : settings[8] & ~1);
        key.SetValue("Settings", settings, RegistryValueKind.Binary);
        return true;
    }

    // ---------- Görev çubuğu / masaüstü ince ayarları (Explorer Advanced) ----------

    private const string AdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    public static bool IsTaskbarCentered() => ReadDword("TaskbarAl", 1) == 1;
    public static void SetTaskbarAlignment(bool centered) => WriteDword("TaskbarAl", centered ? 1 : 0);

    public static bool GetShowSeconds() => ReadDword("ShowSecondsInSystemClock", 0) == 1;
    public static void SetShowSeconds(bool show) => WriteDword("ShowSecondsInSystemClock", show ? 1 : 0);

    public static bool GetWidgetsButton() => ReadDword("TaskbarDa", 1) == 1;
    public static void SetWidgetsButton(bool show) => WriteDword("TaskbarDa", show ? 1 : 0);

    public static bool GetDesktopIconsHidden() => ReadDword("HideIcons", 0) == 1;
    public static void SetDesktopIconsHidden(bool hidden) => WriteDword("HideIcons", hidden ? 1 : 0);

    // Arama kutusu: 0 = gizli, 1 = ikon, 2 = arama kutusu
    public static int GetSearchBoxMode() => ReadDword("SearchboxTaskbarMode", 2);
    public static void SetSearchBoxMode(int mode) => WriteDword("SearchboxTaskbarMode", Math.Clamp(mode, 0, 2));

    public static bool GetTaskViewButton() => ReadDword("ShowTaskViewButton", 1) == 1;
    public static void SetTaskViewButton(bool show) => WriteDword("ShowTaskViewButton", show ? 1 : 0);

    // ---------- Dosya Gezgini ----------

    public static bool GetShowFileExtensions() => ReadDword("HideFileExt", 1) == 0;
    public static void SetShowFileExtensions(bool show) => WriteDword("HideFileExt", show ? 0 : 1);

    public static bool GetShowHiddenFiles() => ReadDword("Hidden", 2) == 1;
    public static void SetShowHiddenFiles(bool show) => WriteDword("Hidden", show ? 1 : 2);

    public static bool GetItemCheckBoxes() => ReadDword("AutoCheckSelect", 0) == 1;
    public static void SetItemCheckBoxes(bool show) => WriteDword("AutoCheckSelect", show ? 1 : 0);

    // ---------- Explorer ----------

    /// <summary>Explorer'ı yeniden başlatır (açık klasör pencereleri kapanır).</summary>
    public static async Task RestartExplorerAsync()
    {
        foreach (var process in Process.GetProcessesByName("explorer"))
        {
            try
            {
                process.Kill();
            }
            catch
            {
                // Zaten kapanmış olabilir.
            }
        }

        await Task.Delay(1000);

        if (Process.GetProcessesByName("explorer").Length == 0)
            Process.Start("explorer.exe");
    }

    public static bool RefreshIconCache()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("ie4uinit.exe", "-show")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            process?.WaitForExit(5000);
            return process is not null;
        }
        catch
        {
            return false;
        }
    }

    // ---------- Dock görünümü (şeffaflık) ----------

    public enum DockAppearance
    {
        Default = 0,
        Transparent = 1,
        Acrylic = 2,
        Blur = 3
    }

    /// <summary>Görev çubuğuna şeffaflık / akrilik / blur uygular.</summary>
    public static bool SetDockAppearance(DockAppearance appearance)
    {
        var hwnd = FindWindow("Shell_TrayWnd", null);
        if (hwnd == IntPtr.Zero)
            return false;

        var policy = appearance switch
        {
            DockAppearance.Transparent => new AccentPolicy
            {
                AccentState = AccentState.EnableGradient,
                GradientColor = 0x01000000
            },
            DockAppearance.Acrylic => new AccentPolicy
            {
                AccentState = AccentState.EnableAcrylicBlurBehind,
                GradientColor = IsDarkTheme() ? unchecked((int)0xCC000000) : unchecked((int)0xCCFFFFFF)
            },
            DockAppearance.Blur => new AccentPolicy
            {
                AccentState = AccentState.EnableBlurBehind
            },
            _ => new AccentPolicy { AccentState = AccentState.Disabled }
        };

        var ok = ApplyAccent(hwnd, policy);

        var secondary = IntPtr.Zero;
        while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            ApplyAccent(secondary, policy);

        return ok;
    }

    private static bool ApplyAccent(IntPtr hwnd, AccentPolicy policy)
    {
        var size = Marshal.SizeOf<AccentPolicy>();
        var ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, ptr, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WCA_ACCENT_POLICY,
                Data = ptr,
                SizeOfData = size
            };
            return SetWindowCompositionAttribute(hwnd, ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    // ---------- Klasör ikonu ----------

    public static void ApplyFolderIcon(string iconPath)
    {
        if (!File.Exists(iconPath))
            throw new FileNotFoundException("İkon dosyası bulunamadı.", iconPath);

        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinTune");
        Directory.CreateDirectory(dir);
        var target = Path.Combine(dir, "folder.ico");
        File.Copy(iconPath, target, overwrite: true);

        using var key = Registry.CurrentUser.CreateSubKey(
                            @"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons")
                        ?? throw new InvalidOperationException("Shell Icons anahtarı oluşturulamadı.");
        key.SetValue("3", target);
        key.SetValue("4", target);
    }

    public static void RevertFolderIcon()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons", writable: true);
        key?.DeleteValue("3", throwOnMissingValue: false);
        key?.DeleteValue("4", throwOnMissingValue: false);
    }

    // ---------- Varsayılana dönüş ----------

    /// <summary>
    /// Tüm değiştirilebilir ayarları Windows varsayılanlarına döndürür.
    /// Her adım ayrı denenir; hata olsa bile diğerleri uygulanır. Hata mesajları döner.
    /// </summary>
    public static IReadOnlyList<string> ResetToDefaults()
    {
        var errors = new List<string>();

        void Step(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                errors.Add($"{name}: {ex.Message}");
            }
        }

        Step("Görev çubuğu görünürlüğü", () => SetTaskbarVisible(true));
        Step("Otomatik gizleme", () => SetTaskbarAutoHide(false));
        Step("Hizalama", () => SetTaskbarAlignment(true));
        Step("Saniyeler", () => SetShowSeconds(false));
        Step("Widget", () => SetWidgetsButton(true));
        Step("Masaüstü simgeleri", () => SetDesktopIconsHidden(false));
        Step("Arama kutusu", () => SetSearchBoxMode(2));
        Step("Görev görünümü düğmesi", () => SetTaskViewButton(true));
        Step("Dosya uzantıları", () => SetShowFileExtensions(false));
        Step("Gizli dosyalar", () => SetShowHiddenFiles(false));
        Step("Öğe onay kutuları", () => SetItemCheckBoxes(false));
        Step("Dock görünümü", () => SetDockAppearance(DockAppearance.Default));
        Step("Klasör ikonu", RevertFolderIcon);
        Step("Başlangıç", () => SetStartup(false));

        return errors;
    }

    // ---------- Başlangıçta çalıştırma ----------

    public static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValueName) is not null || key?.GetValue(LegacyRunValueName) is not null;
    }

    public static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey)
                        ?? throw new InvalidOperationException("Başlangıç ayarlarına erişilemedi.");

        if (enabled)
        {
            var exe = Environment.ProcessPath
                      ?? Path.Combine(AppContext.BaseDirectory, "WinTune.exe");
            key.SetValue(RunValueName, $"\"{exe}\"");
            key.DeleteValue(LegacyRunValueName, throwOnMissingValue: false);
        }
        else
        {
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
            key.DeleteValue(LegacyRunValueName, throwOnMissingValue: false);
        }
    }

    // ---------- Yardımcılar ----------

    private static int ReadDword(string name, int fallback)
    {
        using var key = Registry.CurrentUser.OpenSubKey(AdvancedKey);
        return key?.GetValue(name) is int value ? value : fallback;
    }

    private static void WriteDword(string name, int value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(AdvancedKey)
                        ?? throw new InvalidOperationException("Explorer ayarlarına erişilemedi.");
        key.SetValue(name, value, RegistryValueKind.DWord);
    }

    private static void BroadcastSettingChange(string area)
    {
        SendMessageTimeout(new IntPtr(0xffff), WM_SETTINGCHANGE, UIntPtr.Zero, area, SMTO_ABORTIFHUNG, 1000, out _);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(int uiAction, int uiParam, string pvParam, int fWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(int uiAction, int uiParam, StringBuilder pvParam, int fWinIni);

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

    private const int WCA_ACCENT_POLICY = 19;

    private enum AccentState
    {
        Disabled = 0,
        EnableGradient = 1,
        EnableTransparentGradient = 2,
        EnableBlurBehind = 3,
        EnableAcrylicBlurBehind = 4,
        EnableHostBackdrop = 5
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public AccentState AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
}
