[Setup]
AppName=ScreenAI
AppVersion=1.0.0
AppPublisher=ScreenAI
DefaultDirName={autopf}\ScreenAI
DefaultGroupName=ScreenAI
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=ScreenAI_Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\ScreenAI.exe

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\ScreenAI"; Filename: "{app}\ScreenAI.exe"
Name: "{group}\ScreenAI"; Filename: "{app}\ScreenAI.exe"

[Run]
Filename: "{app}\ScreenAI.exe"; Description: "Запустить ScreenAI"; Flags: nowait postinstall skipifsilent
