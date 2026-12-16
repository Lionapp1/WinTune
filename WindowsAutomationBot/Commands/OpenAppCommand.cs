using System.Diagnostics;

namespace WindowsAutomationBot.Commands;

public class OpenAppCommand : ICommand
{
    public string Name => "open";
    public string Description => "Uygulama veya URL açar. Örnek: open notepad | open https://x.com";
    public IReadOnlyList<string> Aliases => new[] { "aç", "ac" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Ne açayım? Örnek: open notepad"));

        var target = args[0];

        // URL ise yol güvenlik kontrolüne gerek yok.
        if (Uri.TryCreate(target, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return Start(target);
        }

        // Basit güvenlik: yol içeren hedefleri engelle.
        if (target.Contains("..") || target.Contains('\\') || target.Contains('/'))
        {
            return Task.FromResult(CommandResult.Fail(
                "Güvenlik: yol içeren komutlar engellendi. Sadece uygulama adı girin (örn: notepad) veya bir URL."));
        }

        return Start(target);
    }

    private static Task<CommandResult> Start(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            return Task.FromResult(CommandResult.Ok($"{target} açıldı."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Açılamadı: {ex.Message}"));
        }
    }
}
