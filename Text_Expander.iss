#define MyAppName "Text Expander"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Sebastian"
#define MyAppExeName "Text_Expander.exe"

[Setup]
AppId={{6F9655E6-7D58-49B7-8C29-40CF95A8CDAA}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}

DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}

PrivilegesRequired=lowest

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

Compression=lzma2
SolidCompression=yes

WizardStyle=modern

OutputDir=Installer
OutputBaseFilename=Text_Expander_Setup_{#MyAppVersion}

SetupIconFile=Text_Expander.ico
UninstallDisplayIcon={app}\Text_Expander.ico

CloseApplications=yes
RestartApplications=no

DisableProgramGroupPage=yes

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "autostart"; Description: "Uruchamiaj wraz ze startem systemu"; GroupDescription: "Opcje dodatkowe:"; Flags: checkedonce
Name: "desktopicon"; Description: "Utwórz skrót na pulpicie"; GroupDescription: "Opcje dodatkowe:"; Flags: unchecked

[Files]
Source: "bin\Release\net10.0-windows\win-x64\publish\Text_Expander.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "Text_Expander.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Text Expander"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Text_Expander.ico"

Name: "{autodesktop}\Text Expander"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Text_Expander.ico"; Tasks: desktopicon

Name: "{userstartup}\Text Expander"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Text_Expander.ico"; Tasks: autostart

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Uruchom Text Expander"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{cmd}";
Parameters: "/C taskkill /IM Text_Expander.exe /F";
Flags: runhidden skipifdoesntexist