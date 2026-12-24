#define AppName "MouseBatt"
#define AppVersion "1.3.1"
#define AppExe "MouseBatteryWidget.exe"

[Setup]
AppId={{9EE7DB89-931C-4CC6-A389-26C2F850BBA3}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\MouseBatteryWidget
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=MouseBatt-Setup
SetupIconFile=..\MouseBatteryWidget\Assets\mercury-battery.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Files]
Source: "..\dist\MouseBatteryWidget.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  StartupCommand: String;
  AppPath: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    AppPath := ExpandConstant('{app}\{#AppExe}');
    if RegQueryStringValue(HKCU,
      'Software\Microsoft\Windows\CurrentVersion\Run',
      'Mercury SE Battery Widget', StartupCommand) then
    begin
      if (CompareText(Trim(StartupCommand), '"' + AppPath + '"') = 0) or
         (CompareText(Trim(StartupCommand), AppPath) = 0) then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run',
          'Mercury SE Battery Widget');
    end;
  end;
end;
