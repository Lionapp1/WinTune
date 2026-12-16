using System.Text.Json;

namespace WindowsAutomationBot.Services;

public sealed record UpdateInfo(Version Version, string DownloadUrl, string Notes);

/// <summary>GitHub Releases üzerinden sürüm denetimi ve kurulum paketi indirme.</summary>
public static class UpdateService
{
    private const string RepoApi = "https://api.github.com/repos/Lionapp1/WindowsAutomationBot";

    public static Version CurrentVersion
    {
        get
        {
            var version = typeof(UpdateService).Assembly.GetName().Version ?? new Version(1, 0, 0);
            return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
        }
    }

    /// <summary>Yeni sürüm varsa döner; yoksa null.</summary>
    public static async Task<UpdateInfo?> CheckAsync(CancellationToken ct = default)
    {
        using var http = CreateClient();
        using var response = await http.GetAsync($"{RepoApi}/releases?per_page=30", ct);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));

        UpdateInfo? best = null;
        foreach (var release in doc.RootElement.EnumerateArray())
        {
            if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean())
                continue;
            if (release.TryGetProperty("prerelease", out var pre) && pre.GetBoolean())
                continue;

            var tag = release.GetProperty("tag_name").GetString()?.TrimStart('v', 'V');
            if (!Version.TryParse(tag, out var version))
                continue;

            version = new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
            if (version <= CurrentVersion)
                continue;

            string? url = null;
            if (release.TryGetProperty("assets", out var assets))
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString() ?? "";
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        url = asset.GetProperty("browser_download_url").GetString();
                        break;
                    }
                }
            }

            if (url is null)
                continue;

            if (best is null || version > best.Version)
                best = new UpdateInfo(version, url, release.GetProperty("body").GetString() ?? "");
        }

        return best;
    }

    /// <summary>Kurulum paketini indirir; dosya yolunu döner.</summary>
    public static async Task<string> DownloadAsync(UpdateInfo info, IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        using var http = CreateClient();
        using var response = await http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength;
        var path = Path.Combine(Path.GetTempPath(), "WinTune-Setup.exe");

        await using var source = await response.Content.ReadAsStreamAsync(ct);
        await using var target = File.Create(path);

        var buffer = new byte[81920];
        long readTotal = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), ct);
            readTotal += read;
            if (total is > 0)
                progress?.Report((double)readTotal / total.Value);
        }

        return path;
    }

    public static void RunInstaller(string path) =>
        System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });

    private static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("WinTune");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }
}
