; ─────────────────────────────────────────────────────────────────────────────
; Floppy Launcher — Inno Setup 6 installer script
;
; Prerequisites:
;   1. Build the project in Visual Studio in Release mode first:
;      Build → Configuration Manager → set to Release → Build Solution
;   2. Install Inno Setup 6 (https://jrsoftware.org/isinfo.php)
;   3. Right-click this file → Compile, or open it in the Inno Setup IDE
; ─────────────────────────────────────────────────────────────────────────────

#define MyAppName      "Floppy Launcher"
#define MyAppVersion   "1.0.0"
#define MyAppPublisher "AdamBukovsek"
#define MyAppExeName   "FloppyLauncher.exe"
#define MyAppURL       "https://codeberg.org/AdamBukovsek/floppy-launcher"

; Path to the Release build output
#define BuildDir "..\bin\Release"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputBaseFilename=FloppyLauncher-Setup-{#MyAppVersion}
OutputDir=output
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "autostart"; Description: "Start Floppy Launcher automatically when Windows starts"; GroupDescription: "Startup:"; Flags: unchecked

[Files]
; Main executable from Release build
Source: "{#BuildDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

; Sample launch.txt so users know the format
Source: "..\assets\sample_launch.txt"; DestDir: "{app}"; DestName: "sample_launch.txt"; Flags: ignoreversion isreadme

[Icons]
; Start menu shortcut
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

[Run]
; Offer to launch after install
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Registry]
; Auto-start with Windows (only if user checked the task above)
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
  ValueType: string; ValueName: "{#MyAppName}"; \
  ValueData: """{app}\{#MyAppExeName}"""; \
  Flags: uninsdeletevalue; Tasks: autostart

[UninstallRun]
; Kill the running instance before uninstalling
Filename: "taskkill.exe"; Parameters: "/F /IM {#MyAppExeName}"; Flags: runhidden; RunOnceId: "KillFloppyLauncher"
