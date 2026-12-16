namespace WindowsAutomationBot.Commands;

public class CommandParser
{
    private readonly List<ICommand> _commands = new();

    public CommandParser()
    {
        _commands.Add(new OpenAppCommand());
        _commands.Add(new TypeTextCommand());
        _commands.Add(new HelpCommand(() => _commands));
    }

    public IReadOnlyList<ICommand> Commands => _commands;

    public async Task<CommandResult> ProcessAsync(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return CommandResult.Fail("Boş komut.");

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var cmdName = parts[0].ToLowerInvariant();
        var args = parts.Skip(1).ToArray();

        var command = _commands.FirstOrDefault(c => c.Name == cmdName);
        if (command == null)
        {
            var available = string.Join(", ", _commands.Select(c => c.Name));
            return CommandResult.Fail($"Bilinmeyen komut: '{cmdName}'. Mevcut komutlar: {available}");
        }

        return await command.ExecuteAsync(args);
    }
}
