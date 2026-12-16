using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class TaskbarCommand : ICommand
{
    public string Name => "taskbar";
    public string Description => "Görev çubuğunu (dock) gizler/gösterir. Örnek: taskbar gizle | taskbar göster";
    public IReadOnlyList<string> Aliases => new[] { "dock", "görevçubuğu", "gorevcubugu" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        var mode = args.Length > 0 ? CommandParser.NormalizeName(args[0]) : null;

        bool visible;
        switch (mode)
        {
            case "gizle" or "hide":
                visible = false;
                break;
            case "göster" or "goster" or "show":
                visible = true;
                break;
            case null:
                visible = !SystemService.IsTaskbarVisible();
                break;
            default:
                return Task.FromResult(CommandResult.Fail($"Geçersiz komut: {args[0]}. Kullanım: taskbar gizle | taskbar göster"));
        }

        try
        {
            if (!SystemService.SetTaskbarVisible(visible))
                return Task.FromResult(CommandResult.Fail("Görev çubuğu penceresi bulunamadı."));

            return Task.FromResult(CommandResult.Ok(visible ? "Görev çubuğu gösterildi." : "Görev çubuğu gizlendi."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Görev çubuğu değiştirilemedi: {ex.Message}"));
        }
    }
}
