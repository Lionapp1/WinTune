using System.Text;

namespace WindowsAutomationBot.Commands;

public class CommandParser
{
    private readonly List<ICommand> _commands = new();
    private readonly Dictionary<string, ICommand> _lookup = new(StringComparer.Ordinal);

    public CommandParser()
    {
        Register(new OpenAppCommand());
        Register(new TypeTextCommand());
        Register(new KeyCommand());
        Register(new CopyCommand());
        Register(new ClipCommand());
        Register(new GrabCommand());
        Register(new PasteCommand());
        Register(new FocusCommand());
        Register(new WallpaperCommand());
        Register(new ThemeCommand());
        Register(new AccentCommand());
        Register(new TaskbarCommand());
        Register(new StartupCommand());
        Register(new ScreenshotCommand());
        Register(new OcrCommand());
        Register(new WatchCommand());
        Register(new WaitCommand());
        Register(new ShareCommand());
        Register(new RunScriptCommand());
        Register(new HelpCommand(() => _commands));
    }

    public IReadOnlyList<ICommand> Commands => _commands;

    private void Register(ICommand command)
    {
        _commands.Add(command);
        _lookup.TryAdd(NormalizeName(command.Name), command);
        foreach (var alias in command.Aliases)
            _lookup.TryAdd(NormalizeName(alias), command);
    }

    /// <summary>Türkçe büyük/küçük harf normalizasyonu (I→ı, İ→i).</summary>
    public static string NormalizeName(string value) =>
        value.Replace('İ', 'i').Replace('I', 'ı').ToLowerInvariant();

    public async Task<CommandResult> ProcessAsync(string input, CommandContext context)
    {
        if (string.IsNullOrWhiteSpace(input))
            return CommandResult.Fail("Boş komut.");

        var parts = Tokenize(input);
        if (parts.Length == 0)
            return CommandResult.Fail("Boş komut.");

        var cmdName = NormalizeName(parts[0]);
        var args = parts.Skip(1).ToArray();

        if (!_lookup.TryGetValue(cmdName, out var command))
        {
            var available = string.Join(", ", _commands.Select(c => c.Name));
            return CommandResult.Fail($"Bilinmeyen komut: '{parts[0]}'. Mevcut komutlar: {available}");
        }

        try
        {
            return await command.ExecuteAsync(args, context);
        }
        catch (Exception ex)
        {
            return CommandResult.Fail($"Komut hatası: {ex.Message}");
        }
    }

    /// <summary>Boşlukla ayırır; çift tırnak içindeki boşlukları korur: run "C:\benim betik.txt"</summary>
    private static string[] Tokenize(string input)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        foreach (var ch in input)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && char.IsWhiteSpace(ch))
            {
                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                continue;
            }

            current.Append(ch);
        }

        if (current.Length > 0)
            result.Add(current.ToString());

        return result.ToArray();
    }
}
