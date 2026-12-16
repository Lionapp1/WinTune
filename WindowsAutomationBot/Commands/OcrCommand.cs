using WindowsAutomationBot.Services;

namespace WindowsAutomationBot.Commands;

public class OcrCommand : ICommand
{
    public string Name => "ocr";
    public string Description => "Görseldeki (varsayılan: son aktif pencere) metni okur ve panoya kopyalar. Örnek: ocr | ocr resim.png";
    public IReadOnlyList<string> Aliases => new[] { "oku" };

    public async Task<CommandResult> ExecuteAsync(string[] args, CommandContext context)
    {
        try
        {
            var path = args.Length > 0
                ? string.Join(" ", args)
                : ScreenCaptureService.Capture();

            var text = await OcrService.RecognizeFileAsync(path);
            if (string.IsNullOrWhiteSpace(text))
                return CommandResult.Fail($"OCR metin bulamadı ({path}).");

            ClipboardService.SetText(text);
            return CommandResult.Ok($"OCR tamam ({path}). Panoya kopyalandı:\n{text}");
        }
        catch (Exception ex)
        {
            return CommandResult.Fail($"OCR hatası: {ex.Message}");
        }
    }
}
