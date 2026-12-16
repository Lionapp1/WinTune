using System.Globalization;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class AccentCommand : ICommand
{
    public string Name => "accent";
    public string Description => "Windows vurgu rengini değiştirir. Örnek: accent #2563EB";
    public IReadOnlyList<string> Aliases => new[] { "vurgu" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        if (args.Length == 0)
            return Task.FromResult(CommandResult.Fail("Renk ver. Örnek: accent #2563EB"));

        var hex = args[0].TrimStart('#');
        if (hex.Length != 6 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
            return Task.FromResult(CommandResult.Fail($"Geçersiz renk: {args[0]}. Örnek: accent #2563EB"));

        try
        {
            SystemService.SetAccent(rgb);
            return Task.FromResult(CommandResult.Ok($"Vurgu rengi ayarlandı: #{hex.ToUpperInvariant()} (bazı alanlar için oturum kapatma gerekebilir)."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandResult.Fail($"Vurgu rengi değiştirilemedi: {ex.Message}"));
        }
    }
}
