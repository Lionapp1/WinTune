using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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

    private readonly CommandParser _parser = new();
    private readonly CommandContext _context;
    private readonly DispatcherTimer _foregroundTimer = new();
    private readonly Microsoft.UI.Dispatching.DispatcherQueue _dispatcher;
    private readonly List<string> _history = new();
    private readonly IntPtr _ownHwnd;
    private int _historyIndex = -1;

    public MainWindow()
    {
        InitializeComponent();

        Title = "Windows Automation Bot";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        _dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(940, 700));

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

        RootGrid.Loaded += (_, _) =>
        {
            AppendMessage("Hazır. Komut bekleniyor... (yardım için: help)", MessageKind.Info);
            CommandTextBox.Focus(FocusState.Programmatic);
        };
    }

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
