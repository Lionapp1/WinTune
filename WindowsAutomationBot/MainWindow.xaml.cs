using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using WindowsAutomationBot.Commands;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot;

public sealed partial class MainWindow : Window
{
    private const string ReadyText = "Hazır. Komut bekleniyor...";

    private readonly CommandParser _parser = new();
    private readonly CommandContext _context;
    private readonly DispatcherTimer _foregroundTimer = new();
    private readonly IntPtr _ownHwnd;

    public MainWindow()
    {
        InitializeComponent();

        _ownHwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);

        _context = new CommandContext
        {
            Write = AppendOutput,
            Dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()
        };
        _context.Execute = line => _parser.ProcessAsync(line, _context);

        // Son aktif harici pencereyi takip et (yapıştır / ekran görüntüsü / OCR için).
        _foregroundTimer.Interval = TimeSpan.FromSeconds(1);
        _foregroundTimer.Tick += (_, _) => WindowService.RememberForegroundIfExternal(_ownHwnd);
        _foregroundTimer.Start();
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        await RunCommandAsync();
    }

    private async void CommandTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            await RunCommandAsync();
        }
    }

    private async Task RunCommandAsync()
    {
        var input = CommandTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(input))
            return;

        AppendOutput($"> {input}");
        CommandTextBox.Text = string.Empty;

        var result = await _parser.ProcessAsync(input, _context);
        AppendOutput(result.Success ? $"[OK] {result.Message}" : $"[HATA] {result.Message}");
    }

    private void AppendOutput(string line)
    {
        var text = OutputTextBlock.Text;
        text = text == ReadyText ? line : text + Environment.NewLine + line;

        // Çıktı sınırsız büyümesin (özellikle pano izleme açıkken).
        if (text.Length > 60_000)
            text = "…" + text[^40_000..];

        OutputTextBlock.Text = text;
        OutputScrollViewer.ChangeView(null, OutputScrollViewer.ScrollableHeight, null, true);
    }
}
