using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class PasteCommand : ICommand
{
    public string Name => "paste";
    public string Description => "Panodaki (veya 'al' ile alınan) metni son aktif pencereye yapıştırır.";
    public IReadOnlyList<string> Aliases => new[] { "yapıştır", "yapistir" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        var fromMemory = ClipboardService.Memory is not null;
        var text = ClipboardService.Memory ?? await ClipboardService.GetTextAsync();
        if (string.IsNullOrEmpty(text))
            return CommandResult.Fail("Pano boş. Önce başka bir yerde kopyala ya da 'copy <metin>' kullan.");

        ClipboardService.SetText(text);
        await Task.Delay(100);

        var target = WindowService.LastExternalWindow;
        if (WindowService.IsWindowAlive(target))
        {
            WindowService.BringToFront(target);
            await Task.Delay(350);
            InputService.SendCombo("ctrl+v");
            var title = WindowService.GetWindowTitle(target);
            var source = fromMemory ? "'al' ile alınan metin" : "pano";
            return CommandResult.Ok($"{source} → \"{title}\" penceresine yapıştırıldı.");
        }

        return CommandResult.Ok("Hedef pencere bulunamadı; metin panoya kopyalandı (Ctrl+V ile yapıştırabilirsin).");
    }
}
