using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class GrabCommand : ICommand
{
    public string Name => "grab";
    public string Description => "Panodaki metni hafızaya alır; sonra 'paste' ile yapıştırılır. (al)";
    public IReadOnlyList<string> Aliases => new[] { "al" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        var text = await ClipboardService.GetTextAsync();
        if (string.IsNullOrEmpty(text))
            return CommandResult.Fail("Pano boş. Önce başka bir yerde metni kopyala (Ctrl+C), sonra 'al' yaz.");

        ClipboardService.Memory = text;
        var preview = text.Length > 120 ? text[..120] + "…" : text;
        return CommandResult.Ok($"Alındı ({text.Length} karakter): {preview}");
    }
}
