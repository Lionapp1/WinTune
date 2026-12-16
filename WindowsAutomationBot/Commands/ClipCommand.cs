using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class ClipCommand : ICommand
{
    public string Name => "clip";
    public string Description => "Panodaki metni gösterir.";
    public IReadOnlyList<string> Aliases => new[] { "pano" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        var text = await ClipboardService.GetTextAsync();
        if (string.IsNullOrEmpty(text))
            return CommandResult.Fail("Pano boş ya da metin içermiyor.");

        return CommandResult.Ok(text);
    }
}
