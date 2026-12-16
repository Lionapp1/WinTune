using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class ScreenshotCommand : ICommand
{
    public string Name => "shot";
    public string Description => "Son aktif pencerenin (yoksa ekranın) görüntüsünü alır. Örnek: shot | shot resim.png";
    public IReadOnlyList<string> Aliases => new[] { "ekran", "screenshot" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        try
        {
            var path = ScreenCaptureService.Capture(args.Length > 0 ? string.Join(" ", args) : null);
            return Task.FromResult(CommandResult.Ok($"Ekran görüntüsü: {path}"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Ekran görüntüsü alınamadı: {ex.Message}"));
        }
    }
}
