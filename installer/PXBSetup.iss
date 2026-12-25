#define MyAppName "Portal Xbox (PXB)"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "Comunidade Portal Xbox"
#define MyAppURL "https://www.portalxbox.com.br/"
#define MyAppExeName "PXBDesktop.exe"

[Setup]
AppId={{7E8E19C4-4A6D-4B48-9B41-4F7C8C82PXB1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={autopf}\PXBApp
DefaultGroupName=Portal Xbox (PXB)
AllowNoIcons=yes
OutputDir=..\dist
OutputBaseFilename=PXB-Windows-Setup-v1.1.0
SetupIconFile=..\assets\pxb.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
RestartApplications=yes
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar ícone na Área de Trabalho"; GroupDescription: "Atalhos adicionais:"; Flags: checkedonce

[Files]
Source: "..\dist\PXB-Portable-v1.1.0\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Portal Xbox (PXB)"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar Portal Xbox"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Portal Xbox (PXB)"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir Portal Xbox (PXB) agora"; Flags: nowait postinstall
