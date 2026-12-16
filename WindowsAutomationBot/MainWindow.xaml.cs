using System.Globalization;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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

    private readonly IntPtr _ownHwnd;
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(8) };
    private bool _initializing;
    private UpdateInfo? _pendingUpdate;

    public MainWindow()
    {
        InitializeComponent();

        Title = "WinTune";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.Resize(new Windows.Graphics.SizeInt32(1200, 760));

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

        _statusTimer.Tick += (_, _) =>
        {
            StatusText.Text = string.Empty;
            StatusIcon.Glyph = string.Empty;
            _statusTimer.Stop();
        };

        RootGrid.Loaded += (_, _) =>
        {
            VersionText.Text = $"Mevcut sürüm: {UpdateService.CurrentVersion}";
            OsText.Text = $"Sistem: Windows {Environment.OSVersion.Version} " +
                          $"({(SystemService.IsWindows11 ? "Windows 11" : "Windows 10")})";

            if (!SystemService.IsWindows11)
            {
                TaskbarAlignCombo.IsEnabled = false;
                TaskbarWidgetsSwitch.IsEnabled = false;
                Win10Note.Visibility = Visibility.Visible;
            }

            LoadSettings();
            ShowStatus("Hazır. Ayarlar seçtiğinde anında uygulanır.", MessageKind.Info);

            // Sessiz güncelleme denetimi (internet yoksa sorun çıkarmaz).
            _ = CheckForUpdatesAsync(userInitiated: false);
        };
    }

    // ---------- Navigasyon ----------

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (PersonalizationPanel is null || SettingsPanel is null)
            return;

        var tag = (args.SelectedItem as NavigationViewItem)?.Tag as string;
        var settings = tag == "settings";
        PersonalizationPanel.Visibility = settings ? Visibility.Collapsed : Visibility.Visible;
        SettingsPanel.Visibility = settings ? Visibility.Visible : Visibility.Collapsed;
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
            TaskViewSwitch.IsOn = SystemService.GetTaskViewButton();
            SearchBoxCombo.SelectedIndex = SystemService.GetSearchBoxMode();
            FileExtSwitch.IsOn = SystemService.GetShowFileExtensions();
            HiddenFilesSwitch.IsOn = SystemService.GetShowHiddenFiles();
            CheckBoxesSwitch.IsOn = SystemService.GetItemCheckBoxes();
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
            ShowStatus(DarkThemeSwitch.IsOn ? "Koyu tema açıldı." : "Açık tema açıldı.", MessageKind.Success);

            // Dock şeffaflığı tema ile uyumlu kalsın.
            if (DockAppearanceCombo.SelectedIndex > 0)
                SystemService.SetDockAppearance((SystemService.DockAppearance)DockAppearanceCombo.SelectedIndex);
        }
        catch (Exception ex)
        {
            ShowStatus($"Tema değiştirilemedi: {ex.Message}", MessageKind.Error);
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
            ShowStatus("Renk gir (örn: #2563EB).", MessageKind.Error);
            return;
        }

        if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            ShowStatus($"Geçersiz renk: {value}", MessageKind.Error);
            return;
        }

        try
        {
            SystemService.SetAccent(rgb);
            ShowStatus($"Vurgu rengi ayarlandı: #{hex.ToUpperInvariant()}", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Vurgu rengi değiştirilemedi: {ex.Message}", MessageKind.Error);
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
            ShowStatus($"Duvar kağıdı değiştirildi: {file.Path}", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Duvar kağıdı seçilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void WallpaperApply_Click(object sender, RoutedEventArgs e)
    {
        var path = WallpaperBox.Text?.Trim();
        if (string.IsNullOrEmpty(path))
        {
            ShowStatus("Duvar kağıdı yolu boş.", MessageKind.Error);
            return;
        }

        try
        {
            SystemService.SetWallpaper(path);
            ShowStatus($"Duvar kağıdı değiştirildi: {path}", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Duvar kağıdı değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void DesktopIconsSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetDesktopIconsHidden(DesktopIconsSwitch.IsOn);
            ShowStatus(DesktopIconsSwitch.IsOn
                ? "Masaüstü simgeleri gizlendi."
                : "Masaüstü simgeleri gösterildi.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Masaüstü simgeleri değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void FolderIconApply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var index = Math.Clamp(FolderIconCombo.SelectedIndex, 0, FolderIconFiles.Length - 1);
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "icons", FolderIconFiles[index]);
            SystemService.ApplyFolderIcon(path);
            var cacheOk = SystemService.RefreshIconCache();
            ShowStatus(cacheOk
                ? "Klasör ikonu uygulandı. Görmek için Explorer'ı yeniden başlat."
                : "Klasör ikonu uygulandı. İkon önbelleği yenilenemedi; Explorer'ı yeniden başlat.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Klasör ikonu uygulanamadı: {ex.Message}", MessageKind.Error);
        }
    }

    private void FolderIconRevert_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SystemService.RevertFolderIcon();
            var cacheOk = SystemService.RefreshIconCache();
            ShowStatus(cacheOk
                ? "Klasör ikonu varsayılana döndü. Görmek için Explorer'ı yeniden başlat."
                : "Klasör ikonu varsayılana döndü. İkon önbelleği yenilenemedi; Explorer'ı yeniden başlat.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Klasör ikonu geri alınamadı: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Dock / görev çubuğu ----------

    private void TaskbarHiddenSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        if (!SystemService.SetTaskbarVisible(!TaskbarHiddenSwitch.IsOn))
            ShowStatus("Görev çubuğu penceresi bulunamadı.", MessageKind.Error);
        else
            ShowStatus(TaskbarHiddenSwitch.IsOn ? "Görev çubuğu gizlendi." : "Görev çubuğu gösterildi.",
                MessageKind.Success);
    }

    private void TaskbarAutoHideSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        if (!SystemService.SetTaskbarAutoHide(TaskbarAutoHideSwitch.IsOn))
            ShowStatus("Otomatik gizleme ayarı yazılamadı.", MessageKind.Error);
        else
            ShowStatus(
                $"Otomatik gizleme {(TaskbarAutoHideSwitch.IsOn ? "açık" : "kapalı")}. Uygulamak için Explorer'ı yeniden başlat.",
                MessageKind.Info);
    }

    private void TaskbarAlignCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetTaskbarAlignment(TaskbarAlignCombo.SelectedIndex == 1);
            ShowStatus("Hizalama kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Hizalama değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void DockAppearanceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing) return;

        var mode = (SystemService.DockAppearance)Math.Max(0, DockAppearanceCombo.SelectedIndex);
        if (!SystemService.SetDockAppearance(mode))
        {
            ShowStatus("Görev çubuğu penceresi bulunamadı.", MessageKind.Error);
            return;
        }

        var label = (DockAppearanceCombo.SelectedItem as ComboBoxItem)?.Content as string ?? mode.ToString();
        ShowStatus($"Dock görünümü uygulandı: {label}", MessageKind.Success);
    }

    private void TaskbarSecondsSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetShowSeconds(TaskbarSecondsSwitch.IsOn);
            ShowStatus("Saniye ayarı kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void TaskbarWidgetsSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetWidgetsButton(TaskbarWidgetsSwitch.IsOn);
            ShowStatus("Widget ayarı kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void TaskViewSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetTaskViewButton(TaskViewSwitch.IsOn);
            ShowStatus("Görev görünümü ayarı kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void SearchBoxCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetSearchBoxMode(Math.Max(0, SearchBoxCombo.SelectedIndex));
            ShowStatus("Arama kutusu ayarı kaydedildi. Uygulamak için Explorer'ı yeniden başlat.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Arama kutusu değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Dosya Gezgini ----------

    private void FileExtSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetShowFileExtensions(FileExtSwitch.IsOn);
            ShowStatus("Uzantı ayarı kaydedildi. Görmek için Gezgin'i yenile (F5).", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void HiddenFilesSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetShowHiddenFiles(HiddenFilesSwitch.IsOn);
            ShowStatus("Gizli dosya ayarı kaydedildi. Görmek için Gezgin'i yenile (F5).", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void CheckBoxesSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetItemCheckBoxes(CheckBoxesSwitch.IsOn);
            ShowStatus("Onay kutusu ayarı kaydedildi. Görmek için Gezgin'i yenile (F5).", MessageKind.Info);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayar değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private async void RestartExplorer_Click(object sender, RoutedEventArgs e)
    {
        ShowStatus("Explorer yeniden başlatılıyor...", MessageKind.Info);
        try
        {
            await SystemService.RestartExplorerAsync();
            ShowStatus("Explorer yeniden başlatıldı.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Explorer yeniden başlatılamadı: {ex.Message}", MessageKind.Error);
        }
    }

    private void RefreshIconCache_Click(object sender, RoutedEventArgs e)
    {
        if (SystemService.RefreshIconCache())
            ShowStatus("İkon önbelleği yenilendi.", MessageKind.Success);
        else
            ShowStatus("İkon önbelleği yenilenemedi.", MessageKind.Error);
    }

    // ---------- Genel ----------

    private void StartupSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetStartup(StartupSwitch.IsOn);
            ShowStatus(StartupSwitch.IsOn ? "WinTune açılışta başlayacak." : "WinTune açılışta başlamayacak.",
                MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Başlangıç ayarı değiştirilemedi: {ex.Message}", MessageKind.Error);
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

    // ---------- Güncelleme ----------

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e) =>
        await CheckForUpdatesAsync(userInitiated: true);

    private async Task CheckForUpdatesAsync(bool userInitiated)
    {
        CheckUpdatesButton.IsEnabled = false;
        try
        {
            var info = await UpdateService.CheckAsync();
            if (info is null)
            {
                UpdateBar.IsOpen = false;
                if (userInitiated)
                    ShowStatus("Uygulama güncel; yeni sürüm yok.", MessageKind.Success);
                return;
            }

            _pendingUpdate = info;
            UpdateBar.Title = $"Yeni sürüm mevcut: {info.Version}";
            UpdateBar.Message = string.IsNullOrWhiteSpace(info.Notes)
                ? "Güncellemeyi indirip kurabilirsin."
                : info.Notes;
            UpdateBar.IsOpen = true;
            ShowStatus($"Yeni sürüm bulundu: {info.Version}", MessageKind.Info);
        }
        catch (Exception ex)
        {
            if (userInitiated)
                ShowStatus($"Güncelleme denetlenemedi: {ex.Message}", MessageKind.Error);
        }
        finally
        {
            CheckUpdatesButton.IsEnabled = true;
        }
    }

    private async void InstallUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingUpdate is null)
            return;

        InstallUpdateButton.IsEnabled = false;
        UpdateProgress.Visibility = Visibility.Visible;
        try
        {
            var progress = new Progress<double>(p => UpdateProgress.Value = p * 100);
            var path = await UpdateService.DownloadAsync(_pendingUpdate, progress);
            ShowStatus($"Güncelleme indirildi: {path}. Kurulum açılıyor...", MessageKind.Success);
            UpdateService.RunInstaller(path);
            Application.Current.Exit();
        }
        catch (Exception ex)
        {
            ShowStatus($"Güncelleme indirilemedi: {ex.Message}", MessageKind.Error);
            InstallUpdateButton.IsEnabled = true;
            UpdateProgress.Visibility = Visibility.Collapsed;
        }
    }

    // ---------- Sıfırlama ----------

    private async void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<string> errors;
        try
        {
            errors = SystemService.ResetToDefaults();
            LoadSettings();
        }
        catch (Exception ex)
        {
            ShowStatus($"Sıfırlama hatası: {ex.Message}", MessageKind.Error);
            return;
        }

        if (errors.Count > 0)
            ShowStatus($"Bazı adımlar başarısız: {string.Join("; ", errors)}", MessageKind.Error);
        else
            ShowStatus("Ayarlar varsayılana döndü.", MessageKind.Success);

        try
        {
            await SystemService.RestartExplorerAsync();
            ShowStatus("Ayarlar sıfırlandı ve Explorer yeniden başlatıldı.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayarlar sıfırlandı ama Explorer yeniden başlatılamadı: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Durum çubuğu ----------

    private void ShowStatus(string text, MessageKind kind)
    {
        StatusText.Text = text;
        StatusText.Foreground = new SolidColorBrush(kind switch
        {
            MessageKind.Success => Hex(0xFF16A34A),
            MessageKind.Error => Hex(0xFFDC2626),
            _ => Hex(RootGrid.ActualTheme == ElementTheme.Dark ? 0xFF9CA3AFu : 0xFF6B7280u)
        });

        StatusIcon.Glyph = kind switch
        {
            MessageKind.Success => "\uE73E",
            MessageKind.Error => "\uE7BA",
            _ => "\uE946"
        };
        StatusIcon.Foreground = StatusText.Foreground;

        _statusTimer.Stop();
        _statusTimer.Start();
    }

    private static Color Hex(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
}
