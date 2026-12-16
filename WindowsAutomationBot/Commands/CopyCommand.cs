using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class CopyCommand : ICommand
{
    public string Name => "copy";
    public string Description => "Metni panoya kopyalar. Örnek: copy Merhaba dünya";
    public IReadOnlyList<string> Aliases => new[] { "kopyala" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Ne kopyalayayım? Örnek: copy Merhaba"));

        var text = string.Join(" ", args);
        ClipboardService.SetText(text);
        return Task.FromResult(CommandResult.Ok($"Panoya kopyalandı: {Preview(text)}"));
    }

    private static string Preview(string text) => text.Length > 120 ? text[..120] + "…" : text;
}
