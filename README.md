# WinTune

Yerel, **offline**, açık kaynaklı Windows kişiselleştirme ve otomasyon merkezi.

- **Sadece Windows** (WinUI 3 / Windows App SDK) — Windows 10 ve 11
- **AI yok**, temel özellikler internet gerektirmez (yalnızca güncelleme denetimi internete çıkar)
- Modern arayüz: Mica/Acrylic arka plan, sol menü (sidebar), kart tabanlı ayarlar, durum çubuğu
- Açık kaynak (MIT)

> ⚠️ Bu araç Windows ayarlarını (görev çubuğu, tema, ikonlar...) değiştirir. Değişiklikler "Sıfırlama" bölümünden geri alınabilir.

## İki sekme

### Kişiselleştirme
- **Görünüm**: koyu/açık tema · vurgu rengi (8 hazır renk veya özel hex)
- **Masaüstü**: duvar kağıdı seç/uygula · masaüstü simgelerini gizle · klasör ikonu (Mavi, Mor, Yeşil, Turuncu; geri alma destekli)
- **Dock / Görev Çubuğu**: gizle/göster · otomatik gizle · hizalama (sol/orta) · **dock görünümü** (Varsayılan, Şeffaf, Akrilik, Blur) · saatte saniye · widget düğmesi · Explorer'ı yeniden başlat · ikon önbelleğini yenile

### Ayarlar
- **Güncelleme**: mevcut sürüm · "Güncellemeleri denetle" · yeni sürüm varsa bildirim (InfoBar) ve **İndir ve kur**
- **Genel**: Windows açılışında başlat · kişiselleştirme ayarlarına kısayol
- **Sıfırlama**: değiştirilen ayarları Windows varsayılanına döndürür (tema ve duvar kağıdı hariç) ve Explorer'ı yeniden başlatır
- **Hakkında**: sürüm, sistem bilgisi, GitHub bağlantısı

### Otomatik güncelleme nasıl çalışır?
Her başarılı derleme GitHub Releases'e sürüm olarak yayınlanır (`v1.0.<build>` gibi). Uygulama açılışta sessizce yeni sürümü denetler; varsa Ayarlar sekmesinde bildirim gösterir. "İndir ve kur" kurulum paketini indirip başlatır.

## Windows 10 / 11 uyumu
- Temel özellikler (tema, duvar kağıdı, dock şeffaflığı, ikonlar, görev çubuğu gizleme) iki sürümde de çalışır.
- **Hizalama** ve **widget düğmesi** yalnızca Windows 11'de; Windows 10'da bu ayarlar devre dışı görünür.
- Arka plan: Windows 11'de Mica, Windows 10'da Acrylic.

## Kurulum

### Kurulum paketi (önerilen)
Actions → son başarılı çalışma → **WinTune-Setup** artifact'ını indirip `WinTune-Setup.exe`'yi çalıştırın. Başlat menüsü ve masaüstü kısayolu, kaldırma desteğiyle gelir.

### Taşınabilir
**WinTune-win-x64** zip'ini indirip `WinTune.exe`'yi çalıştırın.

### Kaynaktan
- Windows 10 (17763+) veya Windows 11
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (".NET desktop development" ve "Windows application development" iş yükleri)

```
git clone https://github.com/Lionapp1/WindowsAutomationBot.git
cd WindowsAutomationBot
```

`WindowsAutomationBot.sln` dosyasını Visual Studio ile açın, `x64` hedefini seçin ve F5.

## Derleme (CI)

`.github/workflows/build.yml` her push'ta Windows runner'da derler ve iki artifact üretir:

- `WinTune-win-x64.zip` — taşınabilir exe + gerekli dosyalar
- `WinTune-Setup.exe` — Inno Setup kurulumu (Türkçe, kısayollar ve kaldırma desteğiyle)

Sürüm numarası otomatik: `1.0.<çalışma numarası>` (tag push'unda tag adı kullanılır). Push'ta otomatik Release oluşturulur; `v*` etiketi push'layınca da sürüm o etiketle yayınlanır.

## Proje Yapısı

```
WindowsAutomationBot/
├── .github/workflows/build.yml
├── installer/WindowsAutomationBot.iss
├── WindowsAutomationBot.sln
└── WindowsAutomationBot/
    ├── App.xaml / App.xaml.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs   (sekmeli arayüz)
    ├── Assets/
    │   ├── app.ico, appicon.png
    │   └── icons/folder-*.ico                 (klasör ikon seti)
    ├── Commands/                             (komut motoru; arayüzde şimdilik gizli)
    └── Services/
        ├── SystemService.cs                  (tema, dock, ikon, sıfırlama...)
        ├── UpdateService.cs                  (sürüm denetimi, indirme)
        ├── ClipboardService.cs
        ├── InputService.cs
        ├── OcrService.cs
        ├── ScreenCaptureService.cs
        └── WindowService.cs
```

## Komut motoru

Kod tabanında `open`, `type`, `al`, `yapıştır`, `ocr`, `izle`, `paylaş`, `çalıştır` gibi komutlar duruyor. Arayüz şu an kişiselleştirmeye odaklı; komut paneli ileride yeniden eklenebilir.

## Güvenlik Notları

- Bu proje sistem ayarlarını değiştirir; değişiklikleri geri almak için Sıfırlama bölümünü kullanın.
- Tüm değişiklikler kullanıcı hesabına (HKCU) yazılır; kurulum dışında yönetici izni gerekmez.
- Güncelleme denetimi dışında hiçbir veri dışarı gönderilmez.
- Bir güvenlik açığı bulursanız lütfen herkese açık issue yerine özel olarak bildirin.

## Lisans

[MIT](LICENSE)
