# WinTune

Yerel, **offline**, açık kaynaklı Windows kişiselleştirme ve otomasyon merkezi.

- **Sadece Windows** (WinUI 3 / Windows App SDK) — Windows 10 ve 11
- **AI yok**, temel özellikler internet gerektirmez (yalnızca güncelleme denetimi internete çıkar)
- Modern arayüz: Mica/Acrylic arka plan, ikon rayı şeklinde sabit sidebar, kart tabanlı ayarlar, durum çubuğu
- Açık kaynak (MIT)

> ⚠️ Bu araç Windows ayarlarını (görev çubuğu, tema, ikonlar...) değiştirir. Değişiklikler "Sıfırlama" bölümünden geri alınabilir.

## Sayfalar

### Giriş
- Hoş geldin ekranı: Kişiselleştirme, Mağaza, Yenilikler ve Ayarlar'a hızlı erişim kartları
- Sistem özeti (Windows sürümü, uygulama sürümü)

## Kişiselleştirme
- Uygulama arayüzünden kaldırıldı; kod olarak duruyor, ileride tek bir butonla geri açılabilir.
- Tema, görev çubuğu, dock, duvar kağıdı ve dosya Gezginı ayarları yine de SystemService üzerinden programatik olarak değiştirilebilir.
- **Görünüm**: koyu/açık tema · vurgu rengi (8 hazır renk veya özel hex)
- **Masaüstü**: duvar kağıdı seç/uygula · masaüstü simgelerini gizle · klasör ikonu (Mavi, Mor, Yeşil, Turuncu; geri alma destekli)
- **Dock / Görev Çubuğu**: gizle/göster · otomatik gizle · hizalama (sol/orta) · **dock görünümü** (Varsayılan, Şeffaf, Akrilik, Blur) · saatte saniye · widget ve görev görünümü düğmeleri · arama kutusu modu · Explorer'ı yeniden başlat · ikon önbelleğini yenile
- **Dosya Gezgini**: dosya uzantılarını göster · gizli dosyaları göster · öğe onay kutuları

### Ayarlar
- **Güncelleme**: mevcut sürüm · "Güncellemeleri denetle" · yeni sürüm varsa bildirim (InfoBar) ve **İndir ve kur**
- **Genel**: Windows açılışında başlat · kişiselleştirme ayarlarına kısayol
- **Sıfırlama**: değiştirilen ayarları Windows varsayılanına döndürür (tema ve duvar kağıdı hariç) ve Explorer'ı yeniden başlatır
- **Hakkında**: sürüm, sistem bilgisi, GitHub bağlantısı

### Mağaza
- `winget` ile kurulabilen popüler uygulamaların seçili listesi (PowerToys, Files, TranslucentTB, Everything, 7-Zip, VLC...)
- Arama kutusu ve tek tıkla **Kur / Kaldır**; kurulum çıktısı uygulamanın içinde canlı görünür
- winget yoksa (App Installer eksikse) düğmeler otomatik devre dışı

### Yenilikler
- GitHub Release'lerinden sürüm notları; internet yoksa bilgi mesajı gösterir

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
    ├── MainWindow.xaml / MainWindow.xaml.cs   (sidebar arayüz)
    ├── Assets/
    │   ├── app.ico, appicon.png
    │   └── icons/folder-*.ico                 (klasör ikon seti)
    └── Services/
        ├── SystemService.cs                  (tema, dock, ikon, sıfırlama...)
        ├── StoreService.cs                   (winget kataloğu, kurulum)
        └── UpdateService.cs                  (sürüm denetimi, indirme)
```

## Güvenlik Notları

- Bu proje sistem ayarlarını değiştirir; değişiklikleri geri almak için Sıfırlama bölümünü kullanın.
- Tüm değişiklikler kullanıcı hesabına (HKCU) yazılır; kurulum dışında yönetici izni gerekmez.
- Güncelleme denetimi dışında hiçbir veri dışarı gönderilmez.
- Bir güvenlik açığı bulursanız lütfen herkese açık issue yerine özel olarak bildirin.

## Lisans

[MIT](LICENSE)
