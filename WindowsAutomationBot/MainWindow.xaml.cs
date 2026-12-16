using System.Globalization;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot;

public sealed partial class MainWindow : Window
{
    private enum MessageKind { Success, Error, Info }

    private static readonly string[] FolderIconFiles =
    {
        "folder-blue.ico", "folder-purple.ico", "folder-green.ico", "folder-orange.ico"
    };

    private readonly List<string> _logLines = new();
    private readonly IntPtr _ownHwnd;
    private bool _initializing;

    public MainWindow()
    {
        InitializeComponent();

        Title = "Windows Automation Bot";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.Resize(new Windows.Graphics.SizeInt32(1100, 720));

        try
        {
            AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico"));
        }
        catch
        {
            // Pencere ikonu ayarlanamazsa exe'nin gömülü ikonu kullanılır.
        }

        SystemBackdrop = MicaController.IsSupported()
            ? new MicaBackdrop()
            : new DesktopAcrylicBackdrop();

        _ownHwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);

        RootGrid.Loaded += (_, _) =>
        {
            VersionText.Text = $"Sürüm {typeof(App).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"}";
            LoadSettings();
            AppendMessage("Hazır. Ayarlar seçtiğinde anında uygulanır.", MessageKind.Info);
        };
    }

    // ---------- Ayarları yükle ----------

    private void LoadSettings()
    {
        _initializing = true;
        try
        {
            DarkThemeSwitch.IsOn = SystemService.IsDarkTheme();
            WallpaperBox.Text = SystemService.GetWallpaper();
            DesktopIconsSwitch.IsOn = SystemService.GetDesktopIconsHidden();
            TaskbarHiddenSwitch.IsOn = !SystemService.IsTaskbarVisible();
            TaskbarAutoHideSwitch.IsOn = SystemService.IsTaskbarAutoHide();
            TaskbarAlignCombo.SelectedIndex = SystemService.IsTaskbarCentered() ? 1 : 0;
            DockAppearanceCombo.SelectedIndex = 0;
            TaskbarSecondsSwitch.IsOn = SystemService.GetShowSeconds();
            TaskbarWidgetsSwitch.IsOn = SystemService.GetWidgetsButton();
            StartupSwitch.IsOn = SystemService.IsStartupEnabled();
        }
        finally
        {
            _initializing = false;
        }
    }

    // ---------- Görünüm ----------

    private void DarkThemeSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetTheme(DarkThemeSwitch.IsOn);
            AppendMessage(DarkThemeSwitch.IsOn ? "Koyu tema açıldı." : "Açık tema açıldı.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Tema değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void AccentPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string hex })
        {
            AccentHexBox.Text = hex;
            ApplyAccent(hex);
        }
    }

    private void AccentApply_Click(object sender, RoutedEventArgs e) => ApplyAccent(AccentHexBox.Text);

    private void ApplyAccent(string? value)
    {
        var hex = value?.Trim().TrimStart('#');
        if (string.IsNullOrEmpty(hex))
        {
            AppendMessage("Renk gir (örn: #2563EB).", MessageKind.Error);
            return;
        }

        if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            AppendMessage($"Geçersiz renk: {value}", MessageKind.Error);
            return;
        }

        try
        {
            SystemService.SetAccent(rgb);
            AppendMessage($"Vurgu rengi ayarlandı: #{hex.ToUpperInvariant()}", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Vurgu rengi değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Masaüstü ----------

    private async void WallpaperBrowse_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker();
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".bmp");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, _ownHwnd);

            var file = await picker.PickSingleFileAsync();
            if (file is null)
                return;

            WallpaperBox.Text = file.Path;
            SystemService.SetWallpaper(file.Path);
            AppendMessage($"Duvar kağıdı değiştirildi: {file.Path}", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Duvar kağıdı seçilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void WallpaperApply_Click(object sender, RoutedEventArgs e)
    {
        var path = WallpaperBox.Text?.Trim();
        if (string.IsNullOrEmpty(path))
        {
            AppendMessage("Duvar kağıdı yolu boş.", MessageKind.Error);
            return;
        }

        try
        {
            SystemService.SetWallpaper(path);
            AppendMessage($"Duvar kağıdı değiştirildi: {path}", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Duvar kağıdı değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void DesktopIconsSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetDesktopIconsHidden(DesktopIconsSwitch.IsOn);
            AppendMessage(DesktopIconsSwitch.IsOn
                ? "Masaüstü simgeleri gizlendi."
                : "Masaüstü simgeleri gösterildi.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Masaüstü simgeleri değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void FolderIconApply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var index = Math.Clamp(FolderIconCombo.SelectedIndex, 0, FolderIconFiles.Length - 1);
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "icons", FolderIconFiles[index]);
            SystemService.ApplyFolderIcon(path);
            SystemService.RefreshIconCache();
            AppendMessage("Klasör ikonu uygulandı. Görmek için Explorer'ı yeniden başlat.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Klasör ikonu uygulanamadı: {ex.Message}", MessageKind.Error);
        }
    }

    private void FolderIconRevert_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SystemService.RevertFolderIcon();
            SystemService.RefreshIconCache();
            AppendMessage("Klasör ikonu varsayılana döndü. Görmek için Explorer'ı yeniden başlat.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Klasör ikonu geri alınamadı: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Dock / görev çubuğu ----------

    private void TaskbarHiddenSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        if (!SystemService.SetTaskbarVisible(!TaskbarHiddenSwitch.IsOn))
            AppendMessage("Görev çubuğu penceresi bulunamadı.", MessageKind.Error);
        else
            AppendMessage(TaskbarHiddenSwitch.IsOn ? "Görev çubuğu gizlendi." : "Görev çubuğu gösterildi.",
                MessageKind.Success);
    }

    private void TaskbarAutoHideSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        if (!SystemService.SetTaskbarAutoHide(TaskbarAutoHideSwitch.IsOn))
            AppendMessage("Otomatik gizleme ayarı yazılamadı.", MessageKind.Error);
        else
            AppendMessage(
                $"Otomatik gizleme {(TaskbarAutoHideSwitch.IsOn ? "açık" : "kapalı")}. Uygulamak için Explorer'ı yeniden başlat.",
                MessageKind.Info);
    }

    private void TaskbarAlignCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetTaskbarAlignment(TaskbarAlignCombo.SelectedIndex == 1);
            AppendMessage("Hizalama kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            AppendMessage($"Hizalama değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void DockAppearanceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing) return;

        var mode = (SystemService.DockAppearance)Math.Max(0, DockAppearanceCombo.SelectedIndex);
        if (!SystemService.SetDockAppearance(mode))
            AppendMessage("Görev çubuğu penceresi bulunamadı.", MessageKind.Error);
        else
            AppendMessage($"Dock görünümü uygulandı: {mode}", MessageKind.Success);
    }

    private void TaskbarSecondsSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetShowSeconds(TaskbarSecondsSwitch.IsOn);
            AppendMessage("Saniye ayarı kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            AppendMessage($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void TaskbarWidgetsSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetWidgetsButton(TaskbarWidgetsSwitch.IsOn);
            AppendMessage("Widget ayarı kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            AppendMessage($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private async void RestartExplorer_Click(object sender, RoutedEventArgs e)
    {
        AppendMessage("Explorer yeniden başlatılıyor...", MessageKind.Info);
        try
        {
            await SystemService.RestartExplorerAsync();
            AppendMessage("Explorer yeniden başlatıldı.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Explorer yeniden başlatılamadı: {ex.Message}", MessageKind.Error);
        }
    }

    private void RefreshIconCache_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SystemService.RefreshIconCache();
            AppendMessage("İkon önbelleği yenilendi.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"İkon önbelleği yenilenemedi: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Genel ----------

    private void StartupSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetStartup(StartupSwitch.IsOn);
            AppendMessage(StartupSwitch.IsOn ? "Bot açılışta başlayacak." : "Bot açılışta başlamayacak.",
                MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Başlangıç ayarı değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void OpenPersonalizationSettings_Click(object sender, RoutedEventArgs e) =>
        OpenSettingsPage("ms-settings:personalization");

    private void OpenTaskbarSettings_Click(object sender, RoutedEventArgs e) =>
        OpenSettingsPage("ms-settings:taskbar");

    private static void OpenSettingsPage(string uri)
    {
        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch
        {
            // Ayarlar uygulaması açılamazsa sessizce geç.
        }
    }

    // ---------- Sıfırlama ----------

    private async void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SystemService.ResetToDefaults();
            LoadSettings();
            SystemService.RefreshIconCache();
            AppendMessage("Ayarlar varsayılana döndü. Explorer yeniden başlatılıyor...", MessageKind.Info);
            await SystemService.RestartExplorerAsync();
            AppendMessage("Explorer yeniden başlatıldı.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Sıfırlama hatası: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Günlük ----------

    private void ClearLog_Click(object sender, RoutedEventArgs e) => ClearLog();

    private void ClearLog()
    {
        LogPanel.Children.Clear();
        _logLines.Clear();
    }

    private void LogArea_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        var flyout = new MenuFlyout();

        var copy = new MenuFlyoutItem
        {
            Text = "Tümünü kopyala",
            Icon = new FontIcon { Glyph = "\uE8C8" }
        };
        copy.Click += (_, _) => ClipboardService.SetText(string.Join(Environment.NewLine, _logLines));

        var clear = new MenuFlyoutItem
        {
            Text = "Günlüğü temizle",
            Icon = new FontIcon { Glyph = "\uE74D" }
        };
        clear.Click += (_, _) => ClearLog();

        flyout.Items.Add(copy);
        flyout.Items.Add(clear);
        flyout.ShowAt((FrameworkElement)sender, new FlyoutShowOptions { Position = e.GetPosition((UIElement)sender) });
    }

    private void AppendMessage(string text, MessageKind kind)
    {
        _logLines.Add(text);

        var isDark = RootGrid.ActualTheme == ElementTheme.Dark;
        var (background, foreground, accent) = kind switch
        {
            MessageKind.Success => isDark
                ? (Hex(0xFF1F2937), Hex(0xFFF3F4F6), Hex(0xFF22C55E))
                : (Hex(0xFFF9FAFB), Hex(0xFF111827), Hex(0xFF16A34A)),
            MessageKind.Error => isDark
                ? (Hex(0xFF3B1214), Hex(0xFFFECACA), Hex(0xFFEF4444))
                : (Hex(0xFFFFF1F2), Hex(0xFF991B1B), Hex(0xFFDC2626)),
            _ => (Hex(0x00000000), isDark ? Hex(0xFF9CA3AF) : Hex(0xFF6B7280), Hex(0x00000000))
        };

        var textBlock = new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            IsTextSelectionEnabled = true,
            Foreground = new SolidColorBrush(foreground)
        };

        var bubble = new Border
        {
            Child = textBlock,
            Background = new SolidColorBrush(background),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 1, 0, 1)
        };

        if (accent.A != 0)
        {
            bubble.BorderBrush = new SolidColorBrush(accent);
            bubble.BorderThickness = new Thickness(3, 0, 0, 0);
        }

        LogPanel.Children.Add(bubble);
        if (LogPanel.Children.Count > 200)
            LogPanel.Children.RemoveAt(0);

        LogScrollViewer.UpdateLayout();
        LogScrollViewer.ChangeView(null, LogScrollViewer.ScrollableHeight, null, true);
    }

    private static Color Hex(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
}
