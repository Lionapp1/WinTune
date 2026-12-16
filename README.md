# Windows Automation Bot

Yerel, **offline**, açık kaynaklı Windows otomasyon asistanı.

- **Sadece Windows** (WinUI 3 / Windows App SDK)
- **AI yok**, **internet gerekmez** (X/Threads paylaşımı tarayıcı açar)
- Komutlar kural tabanlıdır (basit komut ayrıştırıcı)
- Sohbet benzeri modern arayüz (Mica/Acrylic arka plan, komut geçmişi, hızlı eylemler, ikonlu sağ tık menüsü)
- **Kişiselleştirme sekmesi**: tema, vurgu rengi, duvar kağıdı, dock/görev çubuğu düzeni, masaüstü simgeleri, başlangıç ayarları
- Gömülü **WebView2 tarayıcı** (açılışta Google; adres çubuğu, geri/ileri/yenile) ve web otomasyonu el ele
- Herkes kullanabilir, açık kaynak (MIT)

> ⚠️ Bu araç aktif pencereye yazı yazabilir, tuş gönderebilir ve uygulama açabilir. Sadece güvendiğiniz komutları çalıştırın.

## Komutlar

| Komut | Diğer adları | Ne yapar |
|---|---|---|
| `open <uygulama veya url>` | `aç` | Uygulama veya URL açar |
| `type <metin>` | `yaz` | Aktif pencereye metin yazar |
| `key <tuş>` | `tuş` | Tuş/kısayol gönderir: `key ctrl+shift+t`, `key enter` |
| `copy <metin>` | `kopyala` | Metni panoya kopyalar |
| `clip` | `pano` | Panodaki metni gösterir |
| `grab` | `al` | Panodaki metni hafızaya alır |
| `paste` | `yapıştır` | Hafızadaki/panodaki metni son aktif pencereye yapıştırır |
| `focus <başlık>` | `odakla` | Başlığı eşleşen pencereyi öne getirir |
| `wallpaper <resim>` | `duvar` | Duvar kağıdını değiştirir (argümansız: ayarları açar) |
| `theme <koyu\|açık>` | `tema` | Açık/koyu temayı değiştirir |
| `accent <#RRGGBB>` | `vurgu` | Windows vurgu rengini değiştirir |
| `taskbar <gizle\|göster>` | `dock` | Görev çubuğunu gizler/gösterir |
| `startup <aç\|kapat>` | `başlangıç` | Windows açılışında botu başlatır |
| `shot [dosya]` | `ekran` | Son aktif pencerenin (yoksa ekranın) görüntüsünü alır |
| `ocr [dosya]` | `oku` | Görseldeki metni okur (Windows'un offline OCR'ı) ve panoya kopyalar |
| `watch [on\|off]` | `izle` | Pano izlemeyi açar/kapatır |
| `wait <süre>` | `bekle` | Bekler: `wait 2s`, `wait 500ms` |
| `share <threads\|x> [metin]` | `paylaş` | Paylaşım ekranını hazırlar |
| `run <dosya>` | `çalıştır` | Betik dosyasındaki komutları sırayla çalıştırır |
| `help` | `yardım`, `?` | Komut listesi |

### Akış örnekleri

**Bir yerden metin alıp başka yere yapıştırma:**
1. Hedef uygulamada metni seç, `Ctrl+C` ile kopyala.
2. Bota dön: `al`
3. Yapıştırmak istediğin pencereye geç (bot onu hatırlar).
4. Bota dön: `yapıştır` → metin o pencereye yapıştırılır.

**Ekrandaki önemli kısmı alma:**
1. İçeriğin göründüğü pencereye bak (X gönderisi vb.).
2. Bota dön: `ocr`
3. Bot o pencerenin görüntüsünü alır, metni okur ve panoya kopyalar.
4. İstediğin yere `yapıştır`.

**X'ten Threads'e paylaşım:**
1. X gönderisinin metnini kopyala.
2. `share threads` → Threads açılır, metin panoda hazır.
3. Gönderi kutusuna yapıştır ve paylaş.

> Not: Threads'e tam otomatik gönderim; web arayüzü otomasyonu kırılgan olduğu ve Threads API anahtarı gerektirdiği için kasıtlı olarak yarı otomatik bırakıldı.

### Betik dosyaları

`run` ile satır satır komut çalıştırabilirsin. Boş satırlar ve `#` ile başlayan satırlar yorumdur:

```
# örnek.txt
open notepad
wait 2s
type Merhaba dünya
key ctrl+a
copy her şey seçildi
```

Kullanım: `run örnek.txt` (boşluk içeren yol için tırnak: `run "C:\betikler\örnek.txt"`)

## Gereksinimler

- Windows 10 (17763+) veya Windows 11
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (".NET desktop development" ve "Windows application development" iş yükleri)
- Windows App SDK / WinUI 3 desteği
- WebView2 Runtime (Windows 11'de ve güncel Windows 10'larda Edge ile birlikte hazırdır)
- OCR için Windows dil paketleri (Türkçe/İngilizce; genelde hazırdır)

## Kurulum ve Çalıştırma

1. Bu depoyu klonlayın:

```
git clone https://github.com/Lionapp1/WindowsAutomationBot.git
cd WindowsAutomationBot
```

2. `WindowsAutomationBot.sln` dosyasını Visual Studio 2022 ile açın.

3. NuGet paketlerinin geri yüklenmesini bekleyin.

4. Hedef olarak `x64` seçin ve **F5** ile çalıştırın.

## Derleme (CI)

`.github/workflows/build.yml` her push'ta Windows runner'da derler ve iki artifact üretir:

- `WindowsAutomationBot-win-x64.zip` — taşınabilir exe + gerekli dosyalar
- `WindowsAutomationBot-Setup.exe` — Inno Setup kurulumu (başlat menüsü, masaüstü kısayolu ve kaldırma desteğiyle)

`v*` etiketi push'larsan ikisi de Release'e eklenir. Kurulum için `Setup.exe`'yi çalıştırmak yeterlidir.

## Proje Yapısı

```
WindowsAutomationBot/
├── .github/workflows/build.yml
├── installer/WindowsAutomationBot.iss
├── WindowsAutomationBot.sln
└── WindowsAutomationBot/
    ├── App.xaml / App.xaml.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs
    ├── Assets/app.ico, appicon.png
    ├── Commands/
    │   ├── ICommand.cs / CommandParser.cs / HelpCommand.cs
    │   ├── OpenAppCommand.cs / TypeTextCommand.cs
    │   ├── CopyCommand.cs / ClipCommand.cs / GrabCommand.cs / PasteCommand.cs
    │   ├── KeyCommand.cs / FocusCommand.cs / WaitCommand.cs
    │   ├── WallpaperCommand.cs / ThemeCommand.cs / AccentCommand.cs
    │   ├── TaskbarCommand.cs / StartupCommand.cs
    │   ├── ScreenshotCommand.cs / OcrCommand.cs / WatchCommand.cs
    │   └── ShareCommand.cs / RunScriptCommand.cs
    └── Services/
        ├── ClipboardService.cs
        ├── InputService.cs
        ├── OcrService.cs
        ├── ScreenCaptureService.cs
        ├── SystemService.cs
        └── WindowService.cs
```

## Yeni Komut Ekleme

1. `Commands/` altında `ICommand` arayüzünü uygulayan yeni bir sınıf oluşturun.
2. `CommandParser.cs` içindeki `Register(...)` listesine ekleyin.

## Güvenlik Notları

- Bu proje klavye/fare otomasyonu yapar; kötüye kullanılabilir. Komutları genişletirken dikkatli olun.
- Varsayılan `open` komutu yol içeren girdileri (`\`, `/`, `..`) reddeder; URL'ler ayrıca ele alınır.
- `paste`, `al` ve `ocr` panodaki/pencere içeriğindeki verilerle çalışır; hassas verilerle kullanırken dikkat edin.
- Bir güvenlik açığı bulursanız lütfen bunu herkese açık bir issue olarak paylaşmadan önce özel olarak bildirin.

## Lisans

[MIT](LICENSE)
