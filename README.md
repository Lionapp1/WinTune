# Windows Automation Bot

Yerel, **offline**, açık kaynaklı Windows otomasyon asistanı.

- **Sadece Windows** (WinUI 3 / Windows App SDK)
- **AI yok**, **internet gerekmez**
- Komutlar kural tabanlıdır (basit komut ayrıştırıcı)
- Herkes kullanabilir, açık kaynak (MIT)

> ⚠️ Bu araç aktif pencereye yazı yazabilir ve uygulama açabilir. Sadece güvendiğiniz komutları çalıştırın.

## Özellikler (MVP)

- `open <uygulama>` — Uygulama açar (ör. `open notepad`, `open calc`)
- `type <metin>` — Aktif pencereye metin yazar (ör. `type Merhaba Dünya`)
- `help` — Komut listesini gösterir

## Gereksinimler

- Windows 10 (17763+) veya Windows 11
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (".NET desktop development" ve "Windows application development" iş yükleri)
- Windows App SDK / WinUI 3 desteği

## Kurulum ve Çalıştırma

1. Bu depoyu klonlayın:
   ```powershell
   git clone https://github.com/Lionapp1/WindowsAutomationBot.git
   cd WindowsAutomationBot
   ```
2. `WindowsAutomationBot.sln` dosyasını Visual Studio 2022 ile açın.
3. NuGet paketlerinin geri yüklenmesini bekleyin.
4. Hedef olarak `x64` seçin ve **F5** ile çalıştırın.

## Proje Yapısı

```
WindowsAutomationBot/
├── WindowsAutomationBot.sln
└── WindowsAutomationBot/
    ├── App.xaml / App.xaml.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs
    └── Commands/
        ├── ICommand.cs
        ├── CommandParser.cs
        ├── OpenAppCommand.cs
        ├── TypeTextCommand.cs
        └── HelpCommand.cs
```

## Yeni Komut Ekleme

1. `Commands/` altında `ICommand` arayüzünü uygulayan yeni bir sınıf oluşturun.
2. `CommandParser.cs` içindeki komut listesine ekleyin.

## Güvenlik Notları

- Bu proje klavye/fare otomasyonu yapar; kötüye kullanılabilir. Komutları genişletirken dikkatli olun.
- Varsayılan `open` komutu yol içeren girdileri ( `\`, `/`, `..`) reddeder.
- Bir güvenlik açığı bulursanız lütfen bunu herkese açık bir issue olarak paylaşmadan önce özel olarak bildirin.

## Lisans

[MIT](LICENSE)
