namespace WindowsAutomationBot.Commands;

public class WaitCommand : ICommand
{
    public string Name => "wait";
    public string Description => "Bekler. Örnek: wait 2s | wait 500ms | wait 1500";
    public IReadOnlyList<string> Aliases => new[] { "bekle" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        var ms = args.Length == 0 ? 1000 : ParseDelay(args[0]);
        if (ms < 0)
            return CommandResult.Fail("Geçerli süre gir: 500ms, 2s veya milisaniye (1500).");

        ms = Math.Min(ms, 300_000);
        await Task.Delay(ms);
        return CommandResult.Ok($"{ms} ms beklendi.");
    }

    private static int ParseDelay(string value)
    {
        value = value.Trim().ToLowerInvariant();
        if (value.EndsWith("ms") && int.TryParse(value[..^2], out var ms))
            return ms;
        if (value.EndsWith('s') && int.TryParse(value[..^1], out var s))
            return s * 1000;
        return int.TryParse(value, out var raw) ? raw : -1;
    }
}
