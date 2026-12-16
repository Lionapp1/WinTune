# Windows Automation Bot

Yerel, **offline**, açık kaynaklı Windows kişiselleştirme ve otomasyon merkezi.

- **Sadece Windows** (WinUI 3 / Windows App SDK)
- **AI yok**, **internet gerekmez**
- Modern arayüz: Mica/Acrylic arka plan, kart tabanlı ayar sayfası, günlük paneli
- Herkes kullanabilir, açık kaynak (MIT)

> ⚠️ Bu araç Windows ayarlarını (görev çubuğu, tema, ikonlar...) değiştirir. Değişiklikleri "Sıfırlama" kartından geri alabilirsiniz.

## Neler yapabilir?

Her şey tek sayfada, kart tabanlı arayüzle:

### Görünüm
- Koyu/açık tema değiştirme
- Vurgu rengi: 8 hazır renk veya özel hex (`#2563EB`)

### Masaüstü
- Duvar kağıdı seçme (dosya seçici) veya yol girip uygulama
- Masaüstü simgelerini gizleme/gösterme
- **Klasör ikonu** değiştirme: Mavi, Mor, Yeşil, Turuncu modern ikon seti (geri alma destekli)

### Dock / Görev Çubuğu
- Görev çubuğunu gizle/göster
- Otomatik gizleme
- Hizalama: sol / orta
- **Dock görünümü**: Varsayılan, Şeffaf, Akrilik, Blur
- Saatte saniyeleri göster
- Widget düğmesini aç/kapat
- Explorer'ı yeniden başlat, ikon önbelleğini yenile, Windows görev çubuğu ayarlarını aç

### Genel
- Windows açılışında başlatma
- Windows kişiselleştirme ayarlarına kısayol
- Sürüm bilgisi

### Sıfırlama
- Görev çubuğu, masaüstü simgeleri, ikonlar ve başlangıç ayarlarını Windows varsayılanlarına döndürür (tema ve duvar kağıdına dokunmaz) ve Explorer'ı yeniden başlatır.

> Hizalama, saniye ve widget ayarları registry'ye yazılır; Explorer yeniden başlatılınca uygulanır. Dock şeffaflığı Explorer kapanınca sıfırlanır.

## Kurulum

### Kurulum paketi (önerilen)

Actions → son başarılı çalışma → **WindowsAutomationBot-Setup** artifact'ını indirip `Setup.exe`'yi çalıştırın. Başlat menüsü ve masaüstü kısayolu, kaldırma desteğiyle gelir.

### Taşınabilir

**WindowsAutomationBot-win-x64** zip'ini indirip `WindowsAutomationBot.exe`'yi çalıştırın.

### Kaynaktan

- Windows 10 (17763+) veya Windows 11
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (".NET desktop development" ve "Windows application development" iş yükleri)
- WebView2 Runtime (Windows 11'de ve güncel Windows 10'larda Edge ile birlikte hazırdır)

```
git clone https://github.com/Lionapp1/WindowsAutomationBot.git
cd WindowsAutomationBot
```

`WindowsAutomationBot.sln` dosyasını Visual Studio ile açın, `x64` hedefini seçin ve F5.

## Derleme (CI)

`.github/workflows/build.yml` her push'ta Windows runner'da derler ve iki artifact üretir:

- `WindowsAutomationBot-win-x64.zip` — taşınabilir exe + gerekli dosyalar
- `WindowsAutomationBot-Setup.exe` — Inno Setup kurulumu (Türkçe, kısayollar ve kaldırma desteğiyle)

`v*` etiketi push'larsan ikisi de Release'e eklenir.

## Proje Yapısı

```
WindowsAutomationBot/
├── .github/workflows/build.yml
├── installer/WindowsAutomationBot.iss
├── WindowsAutomationBot.sln
└── WindowsAutomationBot/
    ├── App.xaml / App.xaml.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs   (kişiselleştirme arayüzü)
    ├── Assets/
    │   ├── app.ico, appicon.png
    │   └── icons/folder-*.ico                 (klasör ikon seti)
    ├── Commands/                             (komut motoru; arayüzde şimdilik gizli)
    └── Services/
        ├── SystemService.cs                  (tema, dock, ikon, sıfırlama...)
        ├── ClipboardService.cs
        ├── InputService.cs
        ├── OcrService.cs
        ├── ScreenCaptureService.cs
        └── WindowService.cs
```

## Komut motoru

Kod tabanında `open`, `type`, `al`, `yapıştır`, `ocr`, `izle`, `paylaş`, `çalıştır` gibi komutlar duruyor. Arayüz şu an kişiselleştirmeye odaklı; komut paneli ileride yeniden görünür hale getirilebilir.

## Güvenlik Notları

- Bu proje sistem ayarlarını değiştirir; yaptığı değişiklikleri geri almak için Sıfırlama kartını kullanın.
- Klasör ikonu ve görev çubuğu değişiklikleri kullanıcı hesabına (HKCU) yazılır, yönetici izni gerektirmez.
- Bir güvenlik açığı bulursanız lütfen herkese açık issue yerine özel olarak bildirin.

## Lisans

[MIT](LICENSE)
