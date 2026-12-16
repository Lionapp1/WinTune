using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using WindowsAutomationBot.Commands;

namespace WindowsAutomationBot;

public sealed partial class MainWindow : Window
{
    private readonly CommandParser _parser = new();

    public MainWindow()
    {
        InitializeComponent();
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

        var result = await _parser.ProcessAsync(input);
        AppendOutput(result.Success ? $"[OK] {result.Message}" : $"[HATA] {result.Message}");
    }

    private void AppendOutput(string line)
    {
        if (OutputTextBlock.Text == "Hazır. Komut bekleniyor...")
            OutputTextBlock.Text = line;
        else
            OutputTextBlock.Text += Environment.NewLine + line;
    }
}
