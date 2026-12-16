using Microsoft.UI.Dispatching;
using Windows.ApplicationModel.DataTransfer;
using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class WatchCommand : ICommand
{
    private bool _active;
    private Action<string>? _write;
    private DispatcherQueue? _dispatcher;

    public string Name => "watch";
    public string Description => "Pano izlemeyi açar/kapatır. Örnek: watch | watch off";
    public IReadOnlyList<string> Aliases => new[] { "izle" };

    public Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        _dispatcher = context.Dispatcher;
        _write = context.Write;

        var mode = args.FirstOrDefault() is { } m ? CommandParser.NormalizeName(m) : null;
        var wantOff = mode is "off" or "kapat";
        var wantOn = mode is "on" or "aç" or "ac";

        if (wantOff || (!wantOn && _active))
        {
            if (!_active)
                return Task.FromResult(CommandResult.Ok("Pano izleme zaten kapalı."));

            Clipboard.ContentChanged -= OnClipboardChanged;
            _active = false;
            return Task.FromResult(CommandResult.Ok("Pano izleme kapandı."));
        }

        if (!_active)
        {
            Clipboard.ContentChanged += OnClipboardChanged;
            _active = true;
            return Task.FromResult(CommandResult.Ok(
                "Pano izleme açık. Panodaki değişiklikler çıktıya yazılır. Kapatmak için tekrar: watch"));
        }

        return Task.FromResult(CommandResult.Ok("Pano izleme zaten açık."));
    }

    private void OnClipboardChanged(object? sender, object e)
    {
        _dispatcher?.TryEnqueue(async () =>
        {
            try
            {
                var text = await ClipboardService.GetTextAsync();
                var preview = text.Length == 0
                    ? "(metin yok)"
                    : text.Length > 200 ? text[..200] + "…" : text;
                _write?.Invoke($"[pano] {DateTime.Now:HH:mm:ss} {preview.ReplaceLineEndings(" ⏎ ")}");
            }
            catch (Exception ex)
            {
                _write?.Invoke($"[pano] okunamadı: {ex.Message}");
            }
        });
    }
}
