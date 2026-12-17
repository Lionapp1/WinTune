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
    private readonly Microsoft.UI.Dispatching.DispatcherQueue _dispatcher;
    private readonly Dictionary<string, TextBlock> _storeOutputs = new();
    private readonly List<Button> _storeButtons = new();
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(8) };
    private bool _initializing;
    private bool _newsLoaded;
    private bool _newsLoading;
    private bool _wingetAvailable = true;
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
        _dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();

        _statusTimer.Tick += (_, _) =>
        {
            StatusText.Text = string.Empty;
            StatusIcon.Glyph = string.Empty;
            _statusTimer.Stop();
        };

        RootGrid.Loaded += (_, _) =>
        {
            VersionText.Text = $"Mevcut sürüm: v{UpdateService.CurrentVersion}";
            NewsVersionText.Text = $"Mevcut sürüm: v{UpdateService.CurrentVersion}";
            AboutVersionText.Text = $"v{UpdateService.CurrentVersion}";
            OsText.Text = $"Çalışma ortamı: Windows {Environment.OSVersion.Version} · " +
                          $"{(SystemService.IsWindows11 ? "Windows 11" : "Windows 10")}";

            if (!SystemService.IsWindows11)
            {
                TaskbarAlignCombo.IsEnabled = false;
                TaskbarWidgetsSwitch.IsEnabled = false;
                Win10Note.Visibility = Visibility.Visible;
            }

            LoadSettings();
            UpdateHomeSummary();
            ShowStatus("WinTune hazır. Soldaki menüden mağaza, yenilikler ve ayarlara erişebilirsiniz.", MessageKind.Info);

            // Sessiz güncelleme denetimi (internet yoksa sorun çıkarmaz).
            _ = CheckForUpdatesAsync(userInitiated: false);

            // Mağaza listesini hazırla.
            _ = InitStoreAsync();
        };
    }

    // ---------- Navigasyon ----------

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (HomePanel is null || SettingsPanel is null
            || StorePanel is null || NewsPanel is null)
            return;

        var tag = (args.SelectedItem as NavigationViewItem)?.Tag as string;
        if (tag is not null)
            ShowPage(tag);
    }

    private void ShowPage(string page)
    {
        HomePanel.Visibility = page == "home" ? Visibility.Visible : Visibility.Collapsed;
        StorePanel.Visibility = page == "store" ? Visibility.Visible : Visibility.Collapsed;
        NewsPanel.Visibility = page == "news" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPanel.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;

        if (page == "news")
            _ = LoadNewsAsync();
        if (page == "home")
            UpdateHomeSummary();
    }

    private void HomeTile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string tag })
            return;

        var item = Nav.MenuItems.Concat(Nav.FooterMenuItems)
            .OfType<NavigationViewItem>()
            .FirstOrDefault(i => (i.Tag as string) == tag);

        if (item is not null)
            Nav.SelectedItem = item;
        else
            ShowPage(tag);
    }

    private void UpdateHomeSummary()
    {
        HomeSystemText.Text =
            $"{(SystemService.IsWindows11 ? "Windows 11" : "Windows 10")} · " +
            $"Derleme {Environment.OSVersion.Version} · WinTune v{UpdateService.CurrentVersion} · " +
            $"{(StoreService.Catalog.Count)} onaylı uygulama hazır";
    }

    // ---------- Ayarları yükle ----------

    private void LoadSettings()
    {
        _initializing = true;
        try
        {
            DarkThemeSwitch.IsOn = SystemService.IsDarkTheme();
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
            AutoUpdateSwitch.IsOn = AppSettings.AutoUpdateEnabled;
        }
        finally
        {
            _initializing = false;
        }
    }

    private void AutoUpdateSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        AppSettings.AutoUpdateEnabled = AutoUpdateSwitch.IsOn;
        ShowStatus(AutoUpdateSwitch.IsOn
                ? "Otomatik güncelleme açıldı — yeni sürümler arka planda kurulacak."
                : "Otomatik güncelleme kapatıldı — güncellemeleri manuel denetleyebilirsiniz.",
            MessageKind.Success);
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
            ShowStatus(StartupSwitch.IsOn
                    ? "WinTune artık Windows açılışında otomatik çalışacak."
                    : "WinTune açılışta otomatik çalışmayacak.",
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
                    ShowStatus("Uygulamanız güncel — yeni bir sürüm bulunmuyor.", MessageKind.Success);
                return;
            }

            _pendingUpdate = info;

            // Otomatik güncelleme açıksa (açılıştaki sessiz denetimde) doğrudan uygula:
            // arka planda indir, sessizce kur, uygulamayı kapat. Yeniden açılınca yeni sürüm çalışır.
            if (!userInitiated && AppSettings.AutoUpdateEnabled)
            {
                ShowStatus($"Yeni sürüm bulundu (v{info.Version}) — arka planda güncelleniyor...", MessageKind.Info);
                await ApplyUpdateAsync();
                return;
            }

            // Manuel denetimde kullanıcıya onay verir; "Şimdi güncelle" tek tıkla aynı akışı başlatır.
            UpdateBar.Title = $"Yeni sürüm kullanıma hazır: v{info.Version}";
            UpdateBar.Message = string.IsNullOrWhiteSpace(info.Notes)
                ? "Güncellemeyi indirip sessizce kurmak için aşağıdaki düğmeyi kullanın."
                : info.Notes;
            UpdateBar.IsOpen = true;
            ShowStatus($"Yeni sürüm bulundu — v{info.Version} indirilmeye hazır.", MessageKind.Info);
        }
        catch (Exception ex)
        {
            if (userInitiated)
                ShowStatus($"Güncelleme denetlenemedi: {ex.Message}", MessageKind.Error);
            // Sessiz denetimde hata olursa sessizce geç — kullanıcıyı rahatsız etme.
        }
        finally
        {
            CheckUpdatesButton.IsEnabled = true;
        }
    }

    private async void InstallUpdate_Click(object sender, RoutedEventArgs e) => await ApplyUpdateAsync();

    /// <summary>
    /// Güncellemeyi arka planda indirir, sessiz kurulumu başlatır ve uygulamayı kapatır.
    /// Kullanıcı uygulamayı yeniden açtığında yeni sürüm çalışır.
    /// </summary>
    private async Task ApplyUpdateAsync()
    {
        if (_pendingUpdate is null)
            return;

        InstallUpdateButton.IsEnabled = false;
        CheckUpdatesButton.IsEnabled = false;
        AutoUpdateSwitch.IsEnabled = false;
        UpdateProgress.Visibility = Visibility.Visible;

        try
        {
            ShowStatus("Güncelleme arka planda indiriliyor...", MessageKind.Info);
            var progress = new Progress<double>(p => UpdateProgress.Value = p * 100);
            var path = await UpdateService.DownloadAsync(_pendingUpdate, progress);

            ShowStatus("Güncelleme indirildi. Sessizce kuruluyor; uygulama kapanacak...", MessageKind.Success);
            UpdateService.RunInstaller(path);
            Application.Current.Exit();
        }
        catch (Exception ex)
        {
            ShowStatus($"Güncelleme uygulanamadı: {ex.Message}", MessageKind.Error);
            InstallUpdateButton.IsEnabled = true;
            CheckUpdatesButton.IsEnabled = true;
            AutoUpdateSwitch.IsEnabled = true;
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
            ShowStatus($"Bazı adımlar tamamlanamadı: {string.Join("; ", errors)}", MessageKind.Error);
        else
            ShowStatus("Sistem ayarları varsayılan değerlerine döndürüldü.", MessageKind.Success);

        try
        {
            await SystemService.RestartExplorerAsync();
            ShowStatus("Sistem ayarları sıfırlandı ve Explorer yeniden başlatıldı.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            ShowStatus($"Ayarlar sıfırlandı, ancak Explorer yeniden başlatılamadı: {ex.Message}", MessageKind.Error);
        }
    }

    // ---------- Mağaza ----------

    private static readonly uint[] BadgeColors =
    {
        0xFF2563EB, 0xFF7C3AED, 0xFF0891B2, 0xFF16A34A, 0xFFEA580C, 0xFFDB2777
    };

    private async Task InitStoreAsync()
    {
        BuildStoreList();

        _wingetAvailable = await StoreService.IsWingetAvailableAsync();
        foreach (var button in _storeButtons)
            button.IsEnabled = _wingetAvailable;

        if (_wingetAvailable)
        {
            WingetStatusIcon.Glyph = "\uE73E";
            WingetStatusIcon.Foreground = new SolidColorBrush(Hex(0xFF16A34A));
            WingetNote.Text = "winget hazır · Kurulumlar Microsoft'un paket yöneticisi üzerinden güvenle gerçekleştirilir. " +
                              "Bazı uygulamalar yönetici izni isteyebilir.";
        }
        else
        {
            WingetStatusIcon.Glyph = "\uE7BA";
            WingetStatusIcon.Foreground = new SolidColorBrush(Hex(0xFFDC2626));
            WingetNote.Text = "winget kullanılamıyor · Mağaza özelliklerini etkinleştirmek için " +
                              "Microsoft Store üzerinden App Installer uygulamasını kurun ve sayfayı yenileyin.";
        }
    }

    private void BuildStoreList(string filter = "")
    {
        StoreList.Children.Clear();
        _storeOutputs.Clear();
        _storeButtons.Clear();

        var isDark = RootGrid.ActualTheme == ElementTheme.Dark;
        var secondary = new SolidColorBrush(isDark ? Hex(0xFF9CA3AF) : Hex(0xFF6B7280));
        var index = 0;

        foreach (var app in StoreService.Catalog)
        {
            if (filter.Length > 0 &&
                !app.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !app.Description.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;

            var output = new TextBlock
            {
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed,
                Foreground = secondary
            };
            _storeOutputs[app.WingetId] = output;

            var badge = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Hex(BadgeColors[index++ % BadgeColors.Length])),
                VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock
                {
                    Text = app.Name[..1],
                    FontSize = 16,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Hex(0xFFFFFFFF)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            var text = new StackPanel { Spacing = 2 };
            text.Children.Add(new TextBlock
            {
                Text = app.Name,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
            });
            text.Children.Add(new TextBlock { Text = app.Description, FontSize = 12, Foreground = secondary });
            text.Children.Add(output);

            var actions = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Top };

            var install = new Button { Content = "Kur", Tag = app.WingetId, HorizontalAlignment = HorizontalAlignment.Stretch };
            install.Click += InstallApp_Click;

            var remove = new Button { Content = "Kaldır", Tag = app.WingetId, HorizontalAlignment = HorizontalAlignment.Stretch };
            remove.Click += UninstallApp_Click;

            actions.Children.Add(install);
            actions.Children.Add(remove);
            _storeButtons.Add(install);
            _storeButtons.Add(remove);

            if (!_wingetAvailable)
            {
                install.IsEnabled = false;
                remove.IsEnabled = false;
            }

            var grid = new Grid { ColumnSpacing = 12 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(badge, 0);
            Grid.SetColumn(text, 1);
            Grid.SetColumn(actions, 2);
            grid.Children.Add(badge);
            grid.Children.Add(text);
            grid.Children.Add(actions);

            StoreList.Children.Add(new Border
            {
                Background = new SolidColorBrush(isDark ? Hex(0xFF1F2937) : Hex(0xFFF9FAFB)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Child = grid
            });
        }
    }

    private async void InstallApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string wingetId } button)
            return;

        button.IsEnabled = false;
        button.Content = "Kuruluyor...";

        var output = _storeOutputs.TryGetValue(wingetId, out var block) ? block : null;
        if (output is not null)
        {
            output.Visibility = Visibility.Visible;
            output.Text = string.Empty;
        }

        try
        {
            var exitCode = await StoreService.InstallAsync(wingetId, line =>
                _dispatcher.TryEnqueue(() => AppendStoreOutput(output, line)));

            button.Content = exitCode == 0 ? "✓ Kuruldu" : "Tekrar dene";
            button.IsEnabled = true;
            ShowStatus(exitCode == 0
                    ? $"{wingetId} başarıyla kuruldu."
                    : $"{wingetId} kurulumu tamamlandı (çıkış kodu {exitCode}); uygulama zaten kurulu olabilir.",
                exitCode == 0 ? MessageKind.Success : MessageKind.Error);
        }
        catch (Exception ex)
        {
            button.Content = "Tekrar dene";
            button.IsEnabled = true;
            ShowStatus($"Kurulum başlatılamadı: {ex.Message}", MessageKind.Error);
        }
    }

    private static void AppendStoreOutput(TextBlock? output, string line)
    {
        if (output is null)
            return;

        var text = output.Text.Length == 0 ? line : output.Text + Environment.NewLine + line;
        if (text.Length > 2000)
            text = "…" + text[^1500..];
        output.Text = text;
    }

    private void StoreSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            BuildStoreList(sender.Text?.Trim() ?? "");
    }

    private async void UninstallApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string wingetId } button)
            return;

        button.IsEnabled = false;

        var output = _storeOutputs.TryGetValue(wingetId, out var block) ? block : null;
        if (output is not null)
        {
            output.Visibility = Visibility.Visible;
            output.Text = string.Empty;
        }

        try
        {
            var exitCode = await StoreService.UninstallAsync(wingetId, line =>
                _dispatcher.TryEnqueue(() => AppendStoreOutput(output, line)));

            ShowStatus(exitCode == 0
                    ? $"{wingetId} sistemden kaldırıldı."
                    : $"{wingetId} kaldırma işlemi tamamlandı (çıkış kodu {exitCode}); uygulama zaten kurulu olmayabilir.",
                exitCode == 0 ? MessageKind.Success : MessageKind.Error);
        }
        catch (Exception ex)
        {
            ShowStatus($"Kaldırma başlatılamadı: {ex.Message}", MessageKind.Error);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    // ---------- Yenilikler ----------

    private void RefreshNews_Click(object sender, RoutedEventArgs e) => _ = LoadNewsAsync(force: true);

    private async Task LoadNewsAsync(bool force = false)
    {
        if (_newsLoading || (_newsLoaded && !force))
            return;

        _newsLoading = true;
        NewsStatus.Text = "Son sürümler yükleniyor...";
        if (force)
            ReleasesList.Children.Clear();

        try
        {
            var releases = await UpdateService.GetReleasesAsync();
            _newsLoaded = true;
            NewsStatus.Text = releases.Count == 0 ? "Henüz yayınlanmış bir sürüm notu bulunmuyor." : string.Empty;

            var isDark = RootGrid.ActualTheme == ElementTheme.Dark;
            var secondary = new SolidColorBrush(isDark ? Hex(0xFF9CA3AF) : Hex(0xFF6B7280));
            var accent = new SolidColorBrush(Hex(0xFF2563EB));

            ReleasesList.Children.Clear();
            foreach (var release in releases)
            {
                var stack = new StackPanel { Spacing = 8 };

                // Sürüm başlığı + tarih
                var header = new Grid { ColumnSpacing = 8 };
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var title = new TextBlock
                {
                    Text = release.Name,
                    FontSize = 15,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetColumn(title, 0);
                header.Children.Add(title);

                // Sürüm etiketi
                var tag = new Border
                {
                    Background = accent,
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 3, 8, 3),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = release.Tag,
                        FontSize = 11,
                        Foreground = new SolidColorBrush(Hex(0xFFFFFFFF))
                    }
                };
                Grid.SetColumn(tag, 1);
                header.Children.Add(tag);
                stack.Children.Add(header);

                if (release.PublishedAt is { } date)
                    stack.Children.Add(new TextBlock
                    {
                        Text = $"Yayınlandı: {date.LocalDateTime.ToString("d MMMM yyyy, HH:mm")}",
                        FontSize = 11,
                        Foreground = secondary
                    });

                if (!string.IsNullOrWhiteSpace(release.Body))
                {
                    // Markdown benzeri notları akıllıca ayrıştır: başlıklar, maddeler, ayırıcılar
                    var notes = new StackPanel { Spacing = 5, Margin = new Thickness(0, 2, 0, 0) };
                    foreach (var raw in release.Body.Split('\n'))
                    {
                        var line = raw.Trim();
                        if (line.Length == 0)
                            continue;

                        // Ayırıcı satır — atla
                        if (line is "---" or "***" or "___")
                            continue;

                        // Bölüm başlığı (### Yenilikler)
                        if (line.StartsWith("### "))
                        {
                            notes.Children.Add(new TextBlock
                            {
                                Text = line[4..].Trim(),
                                FontSize = 12,
                                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                                Foreground = new SolidColorBrush(Hex(0xFF2563EB)),
                                Margin = new Thickness(0, 6, 0, 0)
                            });
                            continue;
                        }

                        // Ana başlık (## WinTune vX) — kartta zaten gösteriliyor, atla
                        if (line.StartsWith("## "))
                            continue;

                        // Madde (- veya *)
                        var isBullet = line.StartsWith("- ") || line.StartsWith("* ");
                        var text = isBullet ? line[2..].Trim() : line;

                        // **kalın** işaretlerini temizle
                        text = text.Replace("**", string.Empty);

                        // Kurulum linki satırı — ayrı göster
                        if (text.StartsWith("**Kurulum:**") || text.StartsWith("Kurulum:"))
                        {
                            notes.Children.Add(new TextBlock
                            {
                                Text = text,
                                FontSize = 11,
                                TextWrapping = TextWrapping.Wrap,
                                Foreground = secondary,
                                IsTextSelectionEnabled = true,
                                Margin = new Thickness(0, 4, 0, 0)
                            });
                            continue;
                        }

                        notes.Children.Add(new TextBlock
                        {
                            Text = isBullet ? $"•  {text}" : text,
                            FontSize = 12,
                            TextWrapping = TextWrapping.Wrap,
                            Foreground = secondary,
                            IsTextSelectionEnabled = true
                        });
                    }
                    stack.Children.Add(notes);
                }

                if (!string.IsNullOrEmpty(release.Url) && Uri.TryCreate(release.Url, UriKind.Absolute, out var releaseUri))
                    stack.Children.Add(new HyperlinkButton
                    {
                        Content = "GitHub'da görüntüle →",
                        NavigateUri = releaseUri,
                        FontSize = 12,
                        Margin = new Thickness(0, 2, 0, 0)
                    });

                ReleasesList.Children.Add(new Border
                {
                    Background = new SolidColorBrush(isDark ? Hex(0xFF1F2937) : Hex(0xFFF9FAFB)),
                    BorderBrush = new SolidColorBrush(isDark ? Hex(0xFF374151) : Hex(0xFFE5E7EB)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(16, 14, 16, 14),
                    Child = stack
                });
            }
        }
        catch (Exception ex)
        {
            NewsStatus.Text = $"Sürüm notları yüklenemedi: {ex.Message}";
        }
        finally
        {
            _newsLoading = false;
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
