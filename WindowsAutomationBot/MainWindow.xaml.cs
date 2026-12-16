using System.Globalization;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.UI;
using WindowsAutomationBot.Commands;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot;

public sealed partial class MainWindow : Window
{
    private enum MessageKind { User, Success, Error, Info }

    private const string GoogleUrl = "https://www.google.com";

    private readonly CommandParser _parser = new();
    private readonly CommandContext _context;
    private readonly DispatcherTimer _foregroundTimer = new();
    private readonly Microsoft.UI.Dispatching.DispatcherQueue _dispatcher;
    private readonly List<string> _history = new();
    private readonly IntPtr _ownHwnd;
    private int _historyIndex = -1;
    private bool _initializing;

    public MainWindow()
    {
        InitializeComponent();

        Title = "Windows Automation Bot";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        _dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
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

        _context = new CommandContext
        {
            Write = line => AppendMessage(line, MessageKind.Info),
            Dispatcher = _dispatcher
        };
        _context.Execute = line => _parser.ProcessAsync(line, _context);

        // Son aktif harici pencereyi takip et (yapıştır / ekran görüntüsü / OCR için).
        _foregroundTimer.Interval = TimeSpan.FromSeconds(1);
        _foregroundTimer.Tick += (_, _) => WindowService.RememberForegroundIfExternal(_ownHwnd);
        _foregroundTimer.Start();

        Browser.NavigationCompleted += (_, _) =>
            AddressBox.Text = Browser.Source?.ToString() ?? string.Empty;

        RootGrid.Loaded += (_, _) =>
        {
            LoadSettings();
            AppendMessage("Hazır. Komut bekleniyor... (yardım için: help)", MessageKind.Info);
            CommandTextBox.Focus(FocusState.Programmatic);
        };
    }

    // ---------- Navigasyon ----------

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (BotPanel is null || PersonalizationPanel is null)
            return;

        var tag = (args.SelectedItem as NavigationViewItem)?.Tag as string;
        var personal = tag == "personal";
        BotPanel.Visibility = personal ? Visibility.Collapsed : Visibility.Visible;
        PersonalizationPanel.Visibility = personal ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------- Komut çubuğu ----------

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        await RunCommandAsync();
    }

    private async void CommandTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Enter:
                e.Handled = true;
                await RunCommandAsync();
                break;
            case VirtualKey.Up:
                e.Handled = true;
                HistoryUp();
                break;
            case VirtualKey.Down:
                e.Handled = true;
                HistoryDown();
                break;
        }
    }

    private async void QuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string command })
            return;

        if (command == "__clear")
        {
            MessagesPanel.Children.Clear();
            return;
        }

        await RunCommandTextAsync(command);
    }

    private async Task RunCommandTextAsync(string command)
    {
        CommandTextBox.Text = command;
        await RunCommandAsync();
    }

    private async Task RunCommandAsync()
    {
        var input = CommandTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(input))
            return;

        if (_history.Count == 0 || _history[^1] != input)
            _history.Add(input);
        _historyIndex = -1;

        CommandTextBox.Text = string.Empty;
        AppendMessage(input, MessageKind.User);

        var result = await _parser.ProcessAsync(input, _context);
        AppendMessage(result.Message, result.Success ? MessageKind.Success : MessageKind.Error);
    }

    private void HistoryUp()
    {
        if (_history.Count == 0)
            return;

        _historyIndex = _historyIndex == -1
            ? _history.Count - 1
            : Math.Max(0, _historyIndex - 1);
        SetInputText(_history[_historyIndex]);
    }

    private void HistoryDown()
    {
        if (_historyIndex == -1)
            return;

        _historyIndex = _historyIndex < _history.Count - 1 ? _historyIndex + 1 : -1;
        SetInputText(_historyIndex == -1 ? string.Empty : _history[_historyIndex]);
    }

    private void SetInputText(string text)
    {
        CommandTextBox.Text = text;
        CommandTextBox.SelectionStart = text.Length;
    }

    // ---------- Sağ tık menüsü (ikonlu) ----------

    private void ChatArea_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        var flyout = new MenuFlyout();
        flyout.Items.Add(CreateMenuItem("Panodakini al", "\uE8C8", "al"));
        flyout.Items.Add(CreateMenuItem("Yapıştır", "\uE77F", "yapıştır"));
        flyout.Items.Add(CreateMenuItem("OCR ile oku", "\uE721", "ocr"));
        flyout.Items.Add(CreateMenuItem("Ekran görüntüsü", "\uE722", "ekran"));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateMenuItem("Pano izlemeyi aç/kapat", "\uE890", "izle"));
        flyout.Items.Add(CreateMenuItem("Çıktıyı temizle", "\uE74D", "__clear"));

        flyout.ShowAt(ChatArea, new FlyoutShowOptions { Position = e.GetPosition(ChatArea) });
    }

    private MenuFlyoutItem CreateMenuItem(string text, string glyph, string command)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            Icon = new FontIcon { Glyph = glyph }
        };
        item.Click += async (_, _) =>
        {
            if (command == "__clear")
            {
                MessagesPanel.Children.Clear();
                return;
            }

            await RunCommandTextAsync(command);
        };
        return item;
    }

    // ---------- Gömülü tarayıcı ----------

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CanGoBack)
            Browser.GoBack();
    }

    private void Forward_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CanGoForward)
            Browser.GoForward();
    }

    private void Reload_Click(object sender, RoutedEventArgs e)
    {
        Browser.Reload();
    }

    private void Home_Click(object sender, RoutedEventArgs e)
    {
        Browser.Source = new Uri(GoogleUrl);
    }

    private void Go_Click(object sender, RoutedEventArgs e)
    {
        NavigateToAddress();
    }

    private void AddressBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            NavigateToAddress();
        }
    }

    private void NavigateToAddress()
    {
        var text = AddressBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return;

        Uri? uri = null;
        if (text.Contains("://", StringComparison.Ordinal))
            Uri.TryCreate(text, UriKind.Absolute, out uri);
        else if (!text.Contains(' ') && text.Contains('.'))
            Uri.TryCreate("https://" + text, UriKind.Absolute, out uri);

        // Adres değilse Google'da ara.
        uri ??= new Uri("https://www.google.com/search?q=" + Uri.EscapeDataString(text));
        Browser.Source = uri;
    }

    // ---------- Kişiselleştirme ayarları ----------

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
            TaskbarSecondsSwitch.IsOn = SystemService.GetShowSeconds();
            TaskbarWidgetsSwitch.IsOn = SystemService.GetWidgetsButton();
            StartupSwitch.IsOn = SystemService.IsStartupEnabled();
        }
        finally
        {
            _initializing = false;
        }
    }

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
            AppendMessage(DesktopIconsSwitch.IsOn ? "Masaüstü simgeleri gizlendi." : "Masaüstü simgeleri gösterildi.", MessageKind.Success);
        }
        catch (Exception ex)
        {
            AppendMessage($"Masaüstü simgeleri değiştirilemedi: {ex.Message}", MessageKind.Error);
        }
    }

    private void TaskbarHiddenSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        if (!SystemService.SetTaskbarVisible(!TaskbarHiddenSwitch.IsOn))
            AppendMessage("Görev çubuğu penceresi bulunamadı.", MessageKind.Error);
        else
            AppendMessage(TaskbarHiddenSwitch.IsOn ? "Görev çubuğu gizlendi." : "Görev çubuğu gösterildi.", MessageKind.Success);
    }

    private void TaskbarAutoHideSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        if (!SystemService.SetTaskbarAutoHide(TaskbarAutoHideSwitch.IsOn))
            AppendMessage("Otomatik gizleme ayarı yazılamadı.", MessageKind.Error);
        else
            AppendMessage($"Otomatik gizleme {(TaskbarAutoHideSwitch.IsOn ? "açık" : "kapalı")}. Uygulamak için Explorer'ı yeniden başlat.",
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

    private void StartupSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        try
        {
            SystemService.SetStartup(StartupSwitch.IsOn);
            AppendMessage(StartupSwitch.IsOn ? "Bot açılışta başlayacak." : "Bot açılışta başlamayacak.", MessageKind.Success);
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

    // ---------- Mesajlar ----------

    private void AppendMessage(string text, MessageKind kind)
    {
        var isDark = RootGrid.ActualTheme == ElementTheme.Dark;
        var (background, foreground, accent) = kind switch
        {
            MessageKind.User => (Hex(0xFF2563EB), Hex(0xFFFFFFFF), Hex(0x00000000)),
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
            FontSize = 13,
            IsTextSelectionEnabled = true,
            Foreground = new SolidColorBrush(foreground)
        };

        var bubble = new Border
        {
            Child = textBlock,
            Background = new SolidColorBrush(background),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0, 3, 0, 3),
            HorizontalAlignment = kind == MessageKind.User ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
            MaxWidth = kind == MessageKind.User ? 680 : double.PositiveInfinity
        };

        if (accent.A != 0)
        {
            bubble.BorderBrush = new SolidColorBrush(accent);
            bubble.BorderThickness = new Thickness(3, 0, 0, 0);
        }

        MessagesPanel.Children.Add(bubble);
        if (MessagesPanel.Children.Count > 300)
            MessagesPanel.Children.RemoveAt(0);

        OutputScrollViewer.UpdateLayout();
        OutputScrollViewer.ChangeView(null, OutputScrollViewer.ScrollableHeight, null, true);
    }

    private static Color Hex(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
}
