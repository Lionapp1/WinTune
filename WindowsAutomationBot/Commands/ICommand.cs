using Microsoft.UI.Dispatching;

namespace WindowsAutomationBot.Commands;

public interface ICommand
{
    string Name { get; }
    string Description { get; }
    IReadOnlyList<string> Aliases => Array.Empty<string>();
    Task<CommandResult> ExecuteAsync(string[] args, CommandContext context);
}

/// <summary>Komutlara verilen çalışma ortamı: çıktı yazma, UI thread ve betik yürütme.</summary>
public sealed class CommandContext
{
    public required Action<string> Write { get; init; }
    public required DispatcherQueue Dispatcher { get; init; }

    /// <summary>Betik dosyalarının satır satır komut çalıştırması için.</summary>
    public Func<string, Task<CommandResult>> Execute { get; set; } =
        _ => Task.FromResult(CommandResult.Fail("Komut çalıştırıcı hazır değil."));
}

public class CommandResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;

    public static CommandResult Ok(string message) => new() { Success = true, Message = message };
    public static CommandResult Fail(string message) => new() { Success = false, Message = message };
}
