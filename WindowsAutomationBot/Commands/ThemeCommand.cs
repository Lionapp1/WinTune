using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class ThemeCommand : ICommand
{
    public string Name => "theme";
    public string Description => "Açık/koyu temayı değiştirir. Örnek: theme koyu | theme açık (argümansız: mevcut tema)";
    public IReadOnlyList<string> Aliases => new[] { "tema" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Ok($"Mevcut tema: {(SystemService.IsDarkTheme() ? "koyu" : "açık")}"));

        var mode = CommandParser.NormalizeName(args[0]);
        try
        {
            switch (mode)
            {
                case "koyu" or "dark":
                    SystemService.SetTheme(true);
                    return Task.FromResult(CommandResult.Ok("Tema koyu yapıldı."));
                case "açık" or "acik" or "light":
                    SystemService.SetTheme(false);
                    return Task.FromResult(CommandResult.Ok("Tema açık yapıldı."));
                default:
                    return Task.FromResult(CommandResult.Fail($"Geçersiz tema: {args[0]}. Kullanım: theme koyu | theme açık"));
            }
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Tema değiştirilemedi: {ex.Message}"));
        }
    }
}
