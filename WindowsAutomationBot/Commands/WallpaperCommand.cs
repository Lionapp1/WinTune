using System.Diagnostics;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class WallpaperCommand : ICommand
{
    public string Name => "wallpaper";
    public string Description => "Masaüstü duvar kağıdını değiştirir. Örnek: wallpaper resim.jpg (argümansız: ayarları açar)";
    public IReadOnlyList<string> Aliases => new[] { "duvar", "duvarkağıdı", "duvarkagidi" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
        {
            Process.Start(new ProcessStartInfo("ms-settings:personalization-background") { UseShellExecute = true });
            return Task.FromResult(CommandResult.Ok("Windows kişiselleştirme ayarları açıldı."));
        }

        try
        {
            var path = string.Join(" ", args);
            SystemService.SetWallpaper(path);
            return Task.FromResult(CommandResult.Ok($"Duvar kağıdı değiştirildi: {path}"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Duvar kağıdı değiştirilemedi: {ex.Message}"));
        }
    }
}
