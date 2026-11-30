#define AppName "HoloZens"
#define AppExeName "ScratchTest.exe"
#define BuildDir SourcePath + "..\ScratchTest\bin\Release\"
#ifndef AppVersion
  #define AppVersion GetVersionNumbersString(BuildDir + AppExeName)
#endif

[Setup]
AppId={{5FCE59F2-EE3A-45D6-A9AB-2B8BFCA5A865}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=HoloZens contributors
AppPublisherURL=https://github.com/aaronse/hz-scratch-hologram
AppSupportURL=https://github.com/aaronse/hz-scratch-hologram/issues
DefaultDirName={localappdata}\Programs\HoloZens
PrivilegesRequired=lowest
MinVersion=10.0
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir=..\dist
OutputBaseFilename=HoloZens-{#AppVersion}-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SignedUninstaller=no
CloseApplications=yes
RestartApplications=no

[Files]
Source: "{#BuildDir}{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}{#AppExeName}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}Data\*"; DestDir: "{app}\Data"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#BuildDir}ThirdParty\*"; DestDir: "{app}\ThirdParty"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\HoloZens"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch HoloZens"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup: Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    SuppressibleMsgBox('HoloZens requires Microsoft .NET Framework 4.8 or later.' + #13#10 +
      'Install it from https://dotnet.microsoft.com/download/dotnet-framework/net48 and run Setup again.',
      mbCriticalError, MB_OK, IDOK);
end;
