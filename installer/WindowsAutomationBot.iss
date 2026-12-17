; WinTune - Inno Setup kurulum betiği
; Derlemek için: ISCC.exe installer\WindowsAutomationBot.iss

#define AppName "WinTune"
#define AppExeName "WinTune.exe"
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

[Setup]
AppId={{6C1B0E52-8F0D-4A1B-9C6E-2D7A5B3F1E90}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Lionapp1
; Kullanıcı bazlı kurulum: yönetici izni (UAC) gerekmez; böylece sessiz arka plan güncellemesi mümkün olur.
DefaultDirName={localappdata}\WinTune
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir=Output
OutputBaseFilename=WinTune-Setup
SetupIconFile=..\WindowsAutomationBot\Assets\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline
MinVersion=10.0.17763
DisableProgramGroupPage=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstü kısayolu oluştur"; GroupDescription: "Ek simgeler:"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Uygulamayı başlat"; Flags: nowait postinstall skipifsilent
