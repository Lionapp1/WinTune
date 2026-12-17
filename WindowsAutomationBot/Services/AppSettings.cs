using System.Text.Json;

namespace WindowsAutomationBot.Services;

/// <summary>Kullanıcı tercihlerini kalıcı olarak saklar (%LOCALAPPDATA%\WinTune).</summary>
public static class AppSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WinTune", "settings.json");

    private static SettingsData? _cache;

    /// <summary>Yeni sürüm yayınlandığında otomatik güncelleme yapılsın mı?</summary>
    public static bool AutoUpdateEnabled
    {
        get => Load().AutoUpdate;
        set
        {
            var data = Load();
            data.AutoUpdate = value;
            Save(data);
        }
    }

    private static SettingsData Load()
    {
        if (_cache is not null)
            return _cache;

        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                _cache = JsonSerializer.Deserialize<SettingsData>(json) ?? new SettingsData();
            }
            else
            {
                _cache = new SettingsData();
            }
        }
        catch
        {
            _cache = new SettingsData();
        }

        return _cache;
    }

    private static void Save(SettingsData data)
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(data));
        }
        catch
        {
            // Ayar yazılamazsa sessizce geç; uygulama çalışmaya devam eder.
        }
    }

    private sealed class SettingsData
    {
        public bool AutoUpdate { get; set; } = true;
    }
}
