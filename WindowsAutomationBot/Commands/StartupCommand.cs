using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class StartupCommand : ICommand
{
    public string Name => "startup";
    public string Description => "Windows açılınca botun başlamasını açar/kapatır. Örnek: startup aç | startup kapat";
    public IReadOnlyList<string> Aliases => new[] { "başlangıç", "baslangic" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Ok(
                $"Başlangıçta çalışma: {(SystemService.IsStartupEnabled() ? "açık" : "kapalı")}"));

        var mode = CommandParser.NormalizeName(args[0]);
        try
        {
            switch (mode)
            {
                case "aç" or "ac" or "on":
                    SystemService.SetStartup(true);
                    return Task.FromResult(CommandResult.Ok("Bot Windows açılışında başlayacak."));
                case "kapat" or "off":
                    SystemService.SetStartup(false);
                    return Task.FromResult(CommandResult.Ok("Bot açılışta başlamayacak."));
                default:
                    return Task.FromResult(CommandResult.Fail($"Geçersiz: {args[0]}. Kullanım: startup aç | startup kapat"));
            }
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Başlangıç ayarı değiştirilemedi: {ex.Message}"));
        }
    }
}
