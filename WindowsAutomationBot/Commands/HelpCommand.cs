namespace WindowsAutomationBot.Commands;

public class HelpCommand : ICommand
{
    private readonly Func<IReadOnlyList<ICommand>> _getCommands;

    public HelpCommand(Func<IReadOnlyList<ICommand>> getCommands)
    {
        _getCommands = getCommands;
    }

    public string Name => "help";
    public string Description => "Komut listesini gösterir.";
    public IReadOnlyList<string> Aliases => new[] { "yardım", "yardim", "?" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        var lines = _getCommands().Select(c =>
        {
            var aliases = c.Aliases.Count > 0 ? $" (diğer adları: {string.Join(", ", c.Aliases)})" : "";
            return $"- {c.Name}{aliases}: {c.Description}";
        });
        return Task.FromResult(CommandResult.Ok("Mevcut komutlar:\n" + string.Join("\n", lines)));
    }
}
