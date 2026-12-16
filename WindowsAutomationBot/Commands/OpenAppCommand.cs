using System.Diagnostics;

namespace WindowsAutomationBot.Commands;

public class OpenAppCommand : ICommand
{
    public string Name => "open";
    public string Description => "Bir uygulamayı açar. Örnek: open notepad";

    public Task<CommandResult> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Hangi uygulamayı açayım? Örnek: open notepad"));

        var target = args[0];

        // Basit güvenlik: sadece bilinen uygulama adlarına veya tek kelimelik komutlara izin ver.
        // Kullanıcı isterse bu listeyi genişletebilir.
        if (target.Contains("..") || target.Contains("\\") || target.Contains("/"))
        {
            return Task.FromResult(CommandResult.Fail("Güvenlik: yol içeren komutlar engellendi. Sadece uygulama adı girin (örn: notepad)."));
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = target,
                UseShellExecute = true
            };
            Process.Start(psi);
            return Task.FromResult(CommandResult.Ok($"{target} açıldı."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Açılamadı: {ex.Message}"));
        }
    }
}
