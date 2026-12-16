using Windows.ApplicationModel.DataTransfer;

namespace WindowsAutomationBot.Services;

public static class ClipboardService
{
    /// <summary>"grab" (al) komutuyla panodan alınan son metin.</summary>
    public static string? Memory { get; set; }

    public static void SetText(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
        Clipboard.Flush();
    }

    public static async Task<string> GetTextAsync()
    {
        var content = Clipboard.GetContent();
        if (!content.Contains(StandardDataFormats.Text))
            return string.Empty;

        return await content.GetTextAsync();
    }
}
