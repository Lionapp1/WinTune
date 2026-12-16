using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class KeyCommand : ICommand
{
    public string Name => "key";
    public string Description => "Tuş veya kısayol gönderir. Örnek: key enter | key ctrl+shift+t";
    public IReadOnlyList<string> Aliases => new[] { "tuş", "tus" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Hangi tuş? Örnek: key enter, key ctrl+t"));

        var combo = string.Concat(args);
        try
        {
            InputService.SendCombo(combo);
            return Task.FromResult(CommandResult.Ok($"Gönderildi: {combo}"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Tuş gönderilemedi: {ex.Message}"));
        }
    }
}
