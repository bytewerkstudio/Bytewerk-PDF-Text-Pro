#define MyAppName "Bytewerk PDF Text Pro"
#define MyAppPublisher "Bytewerk Studio"
#define MyAppVersion "1.1.2"
#define MyAppExeName "Bytewerk PDF Text Pro.exe"
#define SourceDir "..\publish\win-x64"

[Setup]
AppId={{0E1DE15F-15CC-45B0-86CE-E8FEED782112}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Bytewerk Studio\Bytewerk PDF Text Pro
DefaultGroupName=Bytewerk Studio
OutputDir=output
OutputBaseFilename=Bytewerk-PDF-Text-Pro-Setup-1.1.2
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#MyAppName}
SetupIconFile=..\src\BytewerkPdfTextPro\Assets\BytewerkPdfTextPro.ico
SetupLogging=yes

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "Desktop-Verknuepfung erstellen"; GroupDescription: "Optionale Verknuepfungen:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{#MyAppName} starten"; Flags: nowait postinstall skipifsilent
