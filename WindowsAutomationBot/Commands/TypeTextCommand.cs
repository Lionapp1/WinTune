using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class TypeTextCommand : ICommand
{
    public string Name => "type";
    public string Description => "Aktif pencereye metin yazar. Örnek: type Merhaba Dünya";
    public IReadOnlyList<string> Aliases => new[] { "yaz" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Ne yazayım? Örnek: type Merhaba"));

        var text = string.Join(" ", args);
        try
        {
            InputService.SendText(text);
            return Task.FromResult(CommandResult.Ok($"Yazıldı: {text}"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Yazılamadı: {ex.Message}"));
        }
    }
}
