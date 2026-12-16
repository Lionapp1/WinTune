namespace WindowsAutomationBot.Commands;

public class RunScriptCommand : ICommand
{
    public string Name => "run";
    public string Description => "Betik dosyasındaki komutları sırayla çalıştırır. Örnek: run ornek.txt";
    public IReadOnlyList<string> Aliases => new[] { "çalıştır", "calistir" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return CommandResult.Fail("Dosya yolu ver. Örnek: run komutlar.txt");

        var path = string.Join(" ", args);
        if (!File.Exists(path))
        {
            var alt = Path.Combine(AppContext.BaseDirectory, path);
            if (File.Exists(alt))
                path = alt;
            else
                return CommandResult.Fail($"Betik bulunamadı: {path}");
        }

        string[] lines;
        try
        {
            lines = await File.ReadAllLinesAsync(path);
        }
        catch (Exception ex)
        {
            return CommandResult.Fail($"Betik okunamadı: {ex.Message}");
        }

        var executed = 0;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            context.Write($"[{i + 1}] > {line}");
            var result = await context.Execute(line);
            context.Write(result.Success ? $"    ✓ {result.Message}" : $"    ✗ {result.Message}");

            if (!result.Success)
                return CommandResult.Fail($"Satır {i + 1} başarısız oldu; betik durduruldu.");

            executed++;
        }

        return CommandResult.Ok($"Betik tamamlandı: {executed} komut çalıştı ({Path.GetFileName(path)}).");
    }
}
