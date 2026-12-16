using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace WindowsAutomationBot.Services;

public sealed record StoreApp(string Name, string Description, string WingetId);

/// <summary>winget üzerinden uygulama arama ve kurma.</summary>
public static class StoreService
{
    public static IReadOnlyList<StoreApp> Catalog { get; } = new[]
    {
        new StoreApp("PowerToys", "Microsoft'un güç araçları seti", "Microsoft.PowerToys"),
        new StoreApp("Files", "Modern dosya yöneticisi", "FilesCommunity.Files"),
        new StoreApp("TranslucentTB", "Şeffaf görev çubuğu", "TranslucentTB.TranslucentTB"),
        new StoreApp("Everything", "Anında dosya arama", "voidtools.Everything"),
        new StoreApp("ShareX", "Ekran görüntüsü ve kayıt", "ShareX.ShareX"),
        new StoreApp("7-Zip", "Arşiv yöneticisi", "7zip.7zip"),
        new StoreApp("VLC", "Medya oynatıcı", "VideoLAN.VLC"),
        new StoreApp("Windows Terminal", "Modern terminal", "Microsoft.WindowsTerminal"),
        new StoreApp("Visual Studio Code", "Kod editörü", "Microsoft.VisualStudioCode"),
        new StoreApp("Notepad++", "Gelişmiş metin editörü", "Notepad++.Notepad++"),
        new StoreApp("Spotify", "Müzik", "Spotify.Spotify"),
        new StoreApp("Discord", "Sohbet", "Discord.Discord")
    };

    public static async Task<bool> IsWingetAvailableAsync()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("winget", "--version")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (process is null)
                return false;

            await process.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Uygulamayı winget ile kurar; çıkış kodunu döner (0 = başarılı).</summary>
    public static Task<int> InstallAsync(string wingetId, Action<string>? output = null) =>
        RunAsync($"install --id \"{wingetId}\" -e --accept-source-agreements --accept-package-agreements --disable-interactivity", output);

    /// <summary>Uygulamayı winget ile kaldırır; çıkış kodunu döner (0 = başarılı).</summary>
    public static Task<int> UninstallAsync(string wingetId, Action<string>? output = null) =>
        RunAsync($"uninstall --id \"{wingetId}\" -e --disable-interactivity", output);

    private static async Task<int> RunAsync(string arguments, Action<string>? output)
    {
        var psi = new ProcessStartInfo("winget", arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = Process.Start(psi)
                            ?? throw new InvalidOperationException("winget başlatılamadı.");

        process.OutputDataReceived += (_, e) =>
        {
            var line = Clean(e.Data);
            if (line is not null) output?.Invoke(line);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            var line = Clean(e.Data);
            if (line is not null) output?.Invoke(line);
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    private static readonly Regex Ansi = new(@"\x1B\[[0-9;?]*[a-zA-Z]", RegexOptions.Compiled);
 = new(@"\x1B\[[0-9;?]*[a-zA-Z]", RegexOptions.Compiled);

    private static string? Clean(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        // İlerleme satırları \r ile yenilenir; son parçayı al.
        var last = line.Split('\r')[^1];
        last = Ansi.Replace(last, string.Empty).Trim();
        return last.Length == 0 ? null : last;
    }
}
