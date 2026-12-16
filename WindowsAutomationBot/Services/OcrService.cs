using Windows.Graphics.Imaging;
using Windows.Globalization;
using Windows.Media.Ocr;
using Windows.Storage;

namespace WindowsAutomationBot.Services;

public static class OcrService
{
    /// <summary>Windows'un yerleşik (offline) OCR motoruyla bir görseldeki metni okur.</summary>
    public static async Task<string> RecognizeFileAsync(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Görsel bulunamadı.", fullPath);

        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
                     ?? OcrEngine.TryCreateFromLanguage(new Language("en-US"))
                     ?? throw new InvalidOperationException("OCR motoru oluşturulamadı (Windows dil paketi eksik olabilir).");

        var file = await StorageFile.GetFileFromPathAsync(fullPath);
        using var stream = await file.OpenAsync(FileAccessMode.Read);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var bitmap = await decoder.GetSoftwareBitmapAsync();

        var result = await engine.RecognizeAsync(bitmap);
        return result.Text;
    }
}
