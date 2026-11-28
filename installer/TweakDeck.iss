#ifndef AppVersion
  #error Pass AppVersion using /DAppVersion=...
#endif
#ifndef AppFileVersion
  #error Pass AppFileVersion using /DAppFileVersion=...
#endif
#ifndef AppBinary
  #error Pass AppBinary using /DAppBinary=...
#endif

[Setup]
AppId={{DB3DC943-0FCE-49C6-B775-B4F8AB7EAA18}
AppName=TweakDeck
AppVersion={#AppVersion}
AppPublisher=TweakDeck
AppPublisherURL=https://github.com/nofears00/TweakDeck
AppSupportURL=https://github.com/nofears00/TweakDeck/issues
DefaultDirName={autopf}\TweakDeck
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
PrivilegesRequired=admin
OutputBaseFilename=TweakDeck-Setup
SetupIconFile=..\TweakDeck\Assets\TweakDeck.ico
VersionInfoVersion={#AppFileVersion}
VersionInfoTextVersion={#AppVersion}
WizardStyle=modern dynamic
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\TweakDeck.exe
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#AppBinary}"; DestDir: "{app}"; DestName: "TweakDeck.exe"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\TweakDeck"; Filename: "{app}\TweakDeck.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\TweakDeck"; Filename: "{app}\TweakDeck.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKLM; Subkey: "SOFTWARE\TweakDeck"; ValueType: string; ValueName: "InstallPath"; ValueData: "{app}"; Flags: uninsdeletevalue uninsdeletekeyifempty

[Run]
Filename: "{app}\TweakDeck.exe"; Description: "Open TweakDeck"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent runascurrentuser
