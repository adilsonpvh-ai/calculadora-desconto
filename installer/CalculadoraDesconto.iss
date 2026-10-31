; Instalador da Calculadora de Desconto.
; Instala e desinstala só o programa. Não cria, não altera e não apaga
; %LOCALAPPDATA%\CalculadoraDesconto\dados.db (T-037).

#define MyAppName "Calculadora de Desconto"
#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#define MyAppExe "CalculadoraDesconto.exe"

[Setup]
AppId={{A7E3C1B2-4F5D-4A18-9C0E-6B2D8F1A0E44}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Calculadora de Desconto Escolar
DefaultDirName=C:\calculadora
DisableDirPage=yes
UsePreviousAppDir=no
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=CalculadoraDesconto-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExe}
PrivilegesRequired=admin
WizardStyle=modern

[Files]
Source: "..\dist\{#MyAppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "Abrir a Calculadora de Desconto"; Flags: nowait postinstall skipifsilent
