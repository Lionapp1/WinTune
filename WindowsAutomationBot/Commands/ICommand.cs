namespace WindowsAutomationBot.Commands;

public interface ICommand
{
    string Name { get; }
    string Description { get; }
    Task<CommandResult> ExecuteAsync(string[] args);
}

public class CommandResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;

    public static CommandResult Ok(string message) => new() { Success = true, Message = message };
    public static CommandResult Fail(string message) => new() { Success = false, Message = message };
}
