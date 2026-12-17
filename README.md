<div align="center">

# WinTune

**Windows için modern, yerel ve açık kaynaklı sistem yönetim merkezi.**

[![Build EXE](https://github.com/Lionapp1/WinTune/actions/workflows/build.yml/badge.svg)](https://github.com/Lionapp1/WinTune/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D4.svg)](https://www.microsoft.com/windows)

</div>

---

## Genel Bakış

**WinTune**, Windows 10 ve 11 için tasarlanmış; uygulama yönetimi, güncelleme takibi ve sistem ayarlarını tek bir arayüzde birleştiren modern bir masaüstü uygulamasıdır. WinUI 3 ve .NET 8 ile geliştirilmiştir.

Temel felsefe: **yerel, hızlı ve saydam.** Çekirdek özellikler internet gerektirmez; yalnızca güncelleme denetimi ve sürüm notları GitHub API üzerinden erişim kullanır.

| Özellik | Açıklama |
| :--- | :--- |
| 🪟 **WinUI 3 / .NET 8** | Windows 10 (17763+) ve Windows 11 ile uyumlu modern arayüz |
| 🎨 **Mica / Acrylic** | İşletim sistemiyle uyumlu, akıcı arka plan efektleri |
| 📦 **Uygulama Mağazası** | `winget` ile onaylı uygulamaları tek tıkla kurma, kaldırma |
| 🔄 **Akıllı Güncelleme** | GitHub Releases üzerinden sessiz sürüm denetimi ve kurulum |
| 📰 **Yenilikler** | Tüm sürüm notlarına uygulama içinden erişim |
| 🔒 **Yerel & Açık Kaynak** | Veri gönderimi yok, MIT lisanslı, denetlenebilir kaynak kod |

> **Not:** WinTune sistem ayarlarını değiştirebilir. Tüm değişiklikler kullanıcı hesabına (HKCU) yazılır ve **Ayarlar → Varsayılana Döndür** bölümünden geri alınabilir.

---

## Ekranlar

### 🏠 Giriş
Uygulamanın merkezî hub'ı. Uygulama mağazası, yenilikler ve ayarlara hızlı erişim kartları ile anlık sistem özeti sunar.

### 📦 Uygulama Mağazası
`winget` kataloğundan seçilmiş popüler uygulamalar (PowerToys, Files, VLC, Visual Studio Code ve daha fazlası).

- Ad veya açıklamaya göre anlık arama
- Tek tıkla **Kur** / **Kaldır** işlemleri
- Komut satırı çıktısının uygulama içinde canlı takibi
- `winget` (App Installer) eksikse işlem düğmeleri otomatik devre dışı kalır

### 📰 Yenilikler
GitHub Releases üzerinden tüm sürüm notları; madde madde düzenlenmiş, sürüm etiketli ve doğrudan GitHub bağlantılı kartlar.

### ⚙️ Ayarlar
- **Yazılım Güncellemesi:** Mevcut sürümü görüntüleme, yeni sürüm denetleme, indir ve kur
- **Genel:** Windows açılışında başlatma, Windows kişiselleştirme ayarlarına kısayol
- **Varsayılana Döndür:** Görev çubuğu, masaüstü simgeleri ve klasör ikonlarını orijinal haline getirme
- **Hakkında:** Sürüm, lisans, geliştirici ve sistem bilgileri

---

## Otomatik Güncelleme

Her başarılı `main` push'unda GitHub Actions Windows ortamında uygulamayı derler ve yeni bir sürüm (`v1.0.<build>`) yayımlar.

- **Otomatik mod (varsayılan açık):** Uygulama açılışta sessizce en son sürümü denetler; yeni sürüm varsa paketi **arka planda indirir**, **sessizce kurar** ve kapanır. Uygulamayı yeniden açtığınızda yeni sürüm çalışır — hiçbir pencereye tıklamanız gerekmez.
- **Manuel mod:** **Ayarlar → Yazılım Güncellemesi** bölümündeki *Otomatik güncelleme* anahtarını kapatın. Yeni sürüm bulunduğunda bildirim gösterilir; **Şimdi güncelle** düğmesi aynı arka plan akışını tek tıkla başlatır.

Kurulum **kullanıcı bazlıdır** (`%LOCALAPPDATA%\WinTune`); yönetici izni (UAC) gerektirmez, bu sayede güncelleme tamamen sessiz çalışır. Tercihiniz `%LOCALAPPDATA%\WinTune\settings.json` dosyasında saklanır.

---

## Kurulum

### Kurulum Paketi (Önerilen)
[Son sürümü indirin](https://github.com/Lionapp1/WinTune/releases/latest) → `WinTune-Setup.exe` dosyasını çalıştırın. Başlat menüsü ve masaüstü kısayolları ile birlikte gelir; Windows ayarlarından kaldırılabilir.

### Taşınabilir Sürüm
`WinTune-win-x64.zip` dosyasını indirip `WinTune.exe`'yi doğrudan çalıştırın. Kurulum gerektirmez.

### Kaynaktan Derleme
**Gereksinimler:** Windows 10 (17763+) veya Windows 11 · [Visual Studio 2022](https://visualstudio.microsoft.com/) (`.NET desktop development` ve `Windows application development` iş yükleri)

```powershell
git clone https://github.com/Lionapp1/WinTune.git
cd WinTune
```

`WinTune.sln` dosyasını Visual Studio ile açın, `x64` hedefini seçin ve `F5` tuşuna basın.

---

## Derleme (CI)

`.github/workflows/build.yml` her push ve `v*` etiketinde Windows runner üzerinde çalışır ve iki artifact üretir:

| Artifact | Açıklama |
| :--- | :--- |
| `WinTune-win-x64.zip` | Taşınabilir uygulama ve gerekli dosyalar |
| `WinTune-Setup.exe` | Inno Setup ile oluşturulan Türkçe kurulum paketi |

Sürüm numarası otomatik hesaplanır (`1.0.<çalışma numarası>`); etiket push'unda etiket adı kullanılır.

---

## Proje Yapısı

```
WinTune/
├── .github/workflows/build.yml         # CI: derleme, paketleme, sürüm notları, release
├── installer/WinTune.iss               # Inno Setup kurulum betiği (kullanıcı bazlı)
├── WinTune.sln
└── WinTune/
    ├── App.xaml / App.xaml.cs           # Uygulama girişi
    ├── MainWindow.xaml / MainWindow.xaml.cs  # Arayüz ve etkileşim mantığı
    ├── WinTune.csproj                   # Proje yapılandırması (.NET 8 / WinUI 3)
    ├── app.manifest
    ├── Assets/
    │   ├── app.ico, appicon.png         # Uygulama ikonu (W monogramı)
    │   └── icons/folder-*.ico           # Klasör ikon seti
    └── Services/
        ├── AppSettings.cs               # Kalıcı kullanıcı tercihleri
        ├── SystemService.cs             # Tema, görev çubuğu, ikon, sıfırlama
        ├── StoreService.cs              # winget kataloğu, kurulum/kaldırma
        └── UpdateService.cs             # Sürüm denetimi, indirme, sessiz kurulum
```

---

## Gizlilik ve Güvenlik

- Güncelleme denetimi ve sürüm notları dışında **hiçbir veri dışarı gönderilmez**.
- Tüm sistem değişiklikleri kullanıcı hesabı (HKCU) düzeyinde yapılır; kurulum dışında yönetici izni gerekmez.
- Değişiklikler **Ayarlar → Varsayılana Döndür** ile geri alınabilir.
- Bir güvenlik açığı tespit ederseniz lütfen herkese açık issue yerine **özel olarak** bildirin.

---

## Lisans

Bu proje [MIT Lisansı](LICENSE) altında dağıtılmaktadır.

<div align="center">

**WinTune** · Windows deneyiminizi sadeleştirin.

</div>
