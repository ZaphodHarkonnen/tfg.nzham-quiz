; Inno Setup script for the NZART Amateur Radio Quiz (Windows installer).
;
; Build the application first, then compile this script with ISCC:
;
;   dotnet publish -c Release -r win-x64 --self-contained true ^
;     -p:PublishSingleFile=true -p:Version=1.2.3 -o artifacts\publish-win-x64
;   iscc /DAppVersion=1.2.3 /DPublishDir=artifacts\publish-win-x64 packaging\installer.iss
;
; AppVersion and PublishDir are supplied on the command line by the release
; pipeline; sensible defaults are provided for a local build.

#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#ifndef PublishDir
  ; Relative to this .iss file, which lives in packaging/.
  #define PublishDir "..\artifacts\publish-win-x64"
#endif

#define AppName "NZART Amateur Radio Quiz"
#define AppPublisher "tfg.nzham-quiz"
#define AppExeName "nzart-quiz.exe"

[Setup]
AppId={{7F2C6B1E-6D2A-4C3B-9E51-5A8D2F4B7C10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\NZART Quiz
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\artifacts
OutputBaseFilename=nzart-quiz-{#AppVersion}-win-x64-setup
SetupIconFile=..\Assets\icon.ico
UninstallDisplayIcon={app}\{#AppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; A per-user install avoids requiring administrator rights.
PrivilegesRequiredOverridesAllowed=dialog
; Minimum supported Windows: 10.
MinVersion=10.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; The whole self-contained publish output. Debug symbols are excluded.
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
