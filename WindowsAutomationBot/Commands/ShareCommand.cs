using System.Diagnostics;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class ShareCommand : ICommand
{
    public string Name => "share";
    public string Description => "X/Threads paylaşımını hazırlar. Örnek: share threads | share x Merhaba";
    public IReadOnlyList<string> Aliases => new[] { "paylaş", "paylas" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return CommandResult.Fail("Nereye paylaşayım? Örnek: share threads | share x [metin]");

        var platform = CommandParser.NormalizeName(args[0]);
        var text = args.Length > 1
            ? string.Join(" ", args[1..])
            : await ClipboardService.GetTextAsync();

        if (string.IsNullOrWhiteSpace(text))
            return CommandResult.Fail("Metin yok: panoya bir şey kopyala ya da 'share threads <metin>' yaz.");

        ClipboardService.SetText(text);

        switch (platform)
        {
            case "x" or "twitter":
                var url = "https://x.com/intent/post?text=" + Uri.EscapeDataString(text);
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
                return CommandResult.Ok("X paylaşım ekranı açıldı (metin panoda da hazır).");

            case "threads":
                Process.Start(new ProcessStartInfo { FileName = "https://www.threads.net/", UseShellExecute = true });
                return CommandResult.Ok(
                    "Threads açıldı; metin panoda hazır. Gönderi kutusuna yapıştırıp paylaşabilirsin. " +
                    "(Otomatik gönderim için Threads API anahtarı gerekir.)");

            default:
                return CommandResult.Fail($"Desteklenen platformlar: threads, x. Verilen: {args[0]}");
        }
    }
}
