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

    public Task<CommandResult> ExecuteAsync(string[] args)
    {
        var lines = _getCommands()
            .Select(c => $"- {c.Name}: {c.Description}");
        return Task.FromResult(CommandResult.Ok("Mevcut komutlar:\n" + string.Join("\n", lines)));
    }
}
