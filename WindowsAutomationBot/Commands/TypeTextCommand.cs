using WindowsInput;
using WindowsInput.Native;

namespace WindowsAutomationBot.Commands;

public class TypeTextCommand : ICommand
{
    public string Name => "type";
    public string Description => "Aktif pencereye metin yazar. Örnek: type Merhaba Dünya";

    public Task<CommandResult> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Ne yazayım? Örnek: type Merhaba"));

        var text = string.Join(" ", args);

        try
        {
            var sim = new InputSimulator();
            sim.Keyboard.TextEntry(text);
            return Task.FromResult(CommandResult.Ok($"Yazıldı: {text}"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Yazılamadı: {ex.Message}"));
        }
    }
}
