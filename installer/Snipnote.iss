; Installer for Snipnote. Built with installer\bauen.ps1, which passes in the version and the finished files.
#ifndef AppVersion
  #error Bitte mit installer\bauen.ps1 bauen
#endif

#define AppName "Snipnote"
#define AppExe "Snipnote.exe"

[Setup]
; The AppId must never change, otherwise an update does not recognize the existing installation
AppId={{6E0B7C52-3D0F-4E0B-9A53-5B1D7F2C8A41}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}
; Setup asks whether to install for the current user (default, no admin rights) or for all users.
; An update keeps the previous choice without asking.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
; If Snipnote is still running, Setup asks to close it. That way no open pictures are lost.
AppMutex=Local\Snipnote.SingleInstance
CloseApplications=no
SetupIconFile=..\src\Snipnote\Assets\Snipnote.ico
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir=out
OutputBaseFilename=Snipnote-Setup-{#AppVersion}

[Languages]
; The first entry applies when Windows uses neither of the two languages
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[CustomMessages]
; Values of AppLanguage in AppSettings.cs
en.AppLanguage=English
de.AppLanguage=German
en.StartMenuIcon=Create a &Start menu shortcut
de.StartMenuIcon=&Startmenü-Eintrag erstellen
en.InUse=Snipnote is still running, possibly for another user who is signed in. Please close it there first and then try again.
de.InUse=Snipnote läuft noch, möglicherweise bei einem anderen angemeldeten Benutzer. Bitte dort zuerst beenden und es dann erneut versuchen.

[Tasks]
Name: "startmenuicon"; Description: "{cm:StartMenuIcon}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[InstallDelete]
; An update also removes shortcuts that are no longer selected
Type: files; Name: "{autoprograms}\{#AppName}.lnk"; Tasks: not startmenuicon
Type: files; Name: "{autodesktop}\{#AppName}.lnk"; Tasks: not desktopicon

[Files]
Source: "out\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: startmenuicon
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; With admin rights, the language must still reach the settings of the user who started Setup
Filename: "{app}\{#AppExe}"; Parameters: "--set-language {cm:AppLanguage}"; Check: IsLanguageNew; Flags: runasoriginaluser
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

var
  PreviousLanguage: String;

{ Without an indent, the left edge of the checkboxes is cut off at 150% scaling }
procedure InitializeWizard;
begin
  WizardForm.TasksList.Offset := ScaleX(4);
  WizardForm.RunList.Offset := ScaleX(4);
  PreviousLanguage := GetPreviousData('Language', '');
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'Language', ActiveLanguage);
end;

{ An update in the same language keeps whatever was set in Snipnote itself. }
function IsLanguageNew: Boolean;
begin
  Result := ActiveLanguage <> PreviousLanguage;
end;

{ AppMutex only covers the own session. Other users may be running the shared installation:
  Windows refuses write access to the file of a running program. }
function IsAppInUse: Boolean;
var
  Stream: TFileStream;
begin
  Result := False;
  if not FileExists(ExpandConstant('{app}\{#AppExe}')) then
    Exit;
  try
    Stream := TFileStream.Create(ExpandConstant('{app}\{#AppExe}'), fmOpenReadWrite or fmShareDenyNone);
    Stream.Free;
  except
    Result := True;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if IsAppInUse then
    Result := CustomMessage('InUse')
  else
    Result := '';
end;

function InitializeUninstall: Boolean;
begin
  Result := not IsAppInUse;
  if not Result then
    SuppressibleMsgBox(CustomMessage('InUse'), mbError, MB_OK, IDOK);
end;

procedure RemoveAutostart(RootKey: Integer; Key: String);
var
  Command: String;
begin
  if RegQueryStringValue(RootKey, Key, '{#AppName}', Command)
    and (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(RootKey, Key, '{#AppName}');
end;

{ Snipnote toggles autostart itself, separately for each user. It is only removed if it points to this installation.
  With admin rights, this covers all users who are signed in. For the others, Windows ignores the leftover entry. }
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Users: TArrayOfString;
  I: Integer;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  RemoveAutostart(HKCU, RunKey);
  if IsAdminInstallMode and RegGetSubkeyNames(HKU, '', Users) then
    for I := 0 to GetArrayLength(Users) - 1 do
      RemoveAutostart(HKU, Users[I] + '\' + RunKey);
end;
