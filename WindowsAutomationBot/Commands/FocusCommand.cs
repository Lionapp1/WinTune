using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class FocusCommand : ICommand
{
    public string Name => "focus";
    public string Description => "Başlığı eşleşen pencereyi öne getirir. Örnek: focus notepad";
    public IReadOnlyList<string> Aliases => new[] { "odakla" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Hangi pencere? Örnek: focus notepad"));

        var query = string.Join(" ", args);
        var hwnd = WindowService.FindVisibleWindow(query);
        if (hwnd == IntPtr.Zero)
            return Task.FromResult(CommandResult.Fail($"'{query}' başlıklı görünür pencere bulunamadı."));

        var title = WindowService.GetWindowTitle(hwnd);
        var ok = WindowService.BringToFront(hwnd);
        return Task.FromResult(ok
            ? CommandResult.Ok($"Öne getirildi: {title}")
            : CommandResult.Fail($"Pencere bulundu ama öne getirilemedi: {title}"));
    }
}
