; Inno Setup script for EmoticonBinder.
; Build with packaging\build-installer.ps1 (which runs `dotnet publish` first,
; then invokes ISCC.exe against this script) rather than running ISCC directly
; — the [Files] section below expects a populated "publish" folder to already
; exist next to this script.

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#define MyAppName "EmoticonBinder"
#define MyAppPublisher "EmoticonBinder"
#define MyAppExeName "EmoticonBinder.App.exe"
#define MyPublishDir "publish"

[Setup]
AppId={{6C9F530B-7C9C-4FD6-8F3F-7A06C5ADC6A7}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=output
OutputBaseFilename=EmoticonBinder-Setup-{#MyAppVersion}
SetupIconFile=..\src\EmoticonBinder.App\Resources\tray.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "{#MyPublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Seed data for a brand-new install only. "onlyifdoesntexist" means this never
; touches a real emoticons.json that's already there from a previous install —
; upgrades and reinstalls always leave existing emoticon data alone.
Source: "..\data\emoticons\emoticons.json"; DestDir: "{userappdata}\EmoticonBinder"; Flags: onlyifdoesntexist
; This version's curated set, dropped next to the exe on every install/update (unlike
; the onlyifdoesntexist copy above). The app diffs this against the user's real library
; on startup and offers to import anything new — see App.xaml.cs CheckForNewSeedEmoticons.
Source: "..\data\emoticons\emoticons.json"; DestDir: "{app}"; DestName: "seed-emoticons.json"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autoprograms}\{#MyAppName} - Manage Emoticons"; Filename: "{app}\{#MyAppExeName}"; Parameters: "--manage"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName} now"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Best-effort: the app has no IPC shutdown hook, so force-close it before
; removing files rather than leaving a locked-file uninstall failure.
Filename: "{cmd}"; Parameters: "/C taskkill /IM {#MyAppExeName} /F"; Flags: runhidden skipifdoesntexist; RunOnceId: "KillEmoticonBinder"

[Registry]
; EmoticonBinder's own AutostartManager writes this Run-key value at runtime
; when "launch on startup" is enabled — the installer never writes it, but
; makes sure a stale entry pointing at the now-deleted exe doesn't survive
; uninstall.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "EmoticonBinder"; Flags: deletevalue uninsdeletevalue
