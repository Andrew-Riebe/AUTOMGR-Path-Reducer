; Installer for the Path Reducer Automation Manager extension (Customer Paid Plugin).
; Made from the template in docs/ALPHACAM/ALPHACAM-md-files/ALPHACAM_INSTALLER.md §13; only section 1 is edited.
; Build it with scripts\Build-Installer.ps1 (stages installer\dist, then runs ISCC).
; Silent install: PathReducer_<version>_Setup.exe /VERYSILENT
; =============================================================================
;  ALPHACAM Automation Manager extension installer (from ALPHACAM_INSTALLER.md §13)
;  Compile with Inno Setup 6.3+ (7.x preferred):  ISCC.exe <this file>
; =============================================================================

; ---- 1. Extension settings: edit these ---------------------------------------
; "Hexagon"  = Hexagon supported plugin: the shim goes into each chosen version's
;              SysMacro\AutomationManager\AutomationManagerExtensions folder
; "Customer" = Customer Paid Plugin:     everything goes into <LICOMDIR>\AutomationManagerExtensions
#define PluginType    "Customer"
#define PluginName    "Path Reducer"
; Folder, shim file and VBA project name, ProgID prefix: shim <PluginFolder>.arb creates COM class <PluginFolder>.Extension
#define PluginFolder  "PathReducer"
#define MainDll       "PathReducer.dll"
#define Publisher     "Hexagon"
; One GUID per plugin, never changed. Keep the doubled opening brace.
#define AppGuid       "{{65AC7135-D89C-47F0-97EF-C706FF1B4256}"
#define MinAcamVer    2026
#define MaxAcamVer    2040
#ifndef PluginVersion
  #define PluginVersion "1.0.0"
#endif
; Folder (relative to this .iss) that holds exactly the files to ship
#ifndef StageDir
  #define StageDir    "dist"
#endif

; ---- 2. Compile-time checks: don't edit --------------------------------------
#define ShimFile PluginFolder + ".arb"
#if Ver < EncodeVer(6,3,0)
  #error Inno Setup 6.3 or later is required.
#endif
#if PluginType != "Hexagon" && PluginType != "Customer"
  #error PluginType must be "Hexagon" or "Customer".
#endif
#if AppGuid == "{{00000000-0000-0000-0000-000000000000}"
  #error Set AppGuid to a new GUID for this plugin.
#endif
#if !FileExists(AddBackslash(SourcePath) + StageDir + "\" + MainDll)
  #error MainDll was not found in StageDir. Build the Release DLL and stage it first.
#endif
#if !FileExists(AddBackslash(SourcePath) + StageDir + "\" + ShimFile)
  #error The shim (PluginFolder + ".arb") was not found in StageDir.
#endif

[Setup]
AppId={#AppGuid}
AppName={#PluginName} for ALPHACAM
AppVersion={#PluginVersion}
AppPublisher={#Publisher}
UninstallDisplayName={#PluginName} for ALPHACAM
#if Ver >= EncodeVer(7,0,0)
SetupArchitecture=x64
#endif
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
#if PluginType == "Customer"
DefaultDirName={code:GetLicomdirExtensionsDir}\{#PluginFolder}
#else
DefaultDirName={autopf}\Hexagon\ALPHACAM Add-In Setup\{#PluginFolder}
#endif
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
CloseApplications=yes
RestartApplications=no
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputDir=Output
OutputBaseFilename={#PluginFolder}_{#PluginVersion}_Setup

#define V

[Files]
; The DLL and its files go into {app} once; RegisterExtension registers the DLL for COM.
Source: "{#StageDir}\{#MainDll}"; DestDir: "{app}"; Flags: ignoreversion; AfterInstall: RegisterExtension
#if PluginType == "Customer"
Source: "{#StageDir}\*"; Excludes: "{#MainDll}"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#else
Source: "{#StageDir}\*"; Excludes: "{#MainDll},{#ShimFile}"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs skipifsourcedoesntexist
; One shim entry per possible ALPHACAM version; the Check keeps the installed, ticked ones.
#sub EmitShim
Source: "{#StageDir}\{#ShimFile}"; DestDir: "{code:AcamExtensionsDir|{#V}}\{#PluginFolder}"; Flags: ignoreversion; Check: VersionSelected('{#V}')
#endsub
#for {V = MinAcamVer; V <= MaxAcamVer; V++} EmitShim
#endif

[Code]
const
  HexagonKey = 'SOFTWARE\Hexagon';
  ExtensionsSubDir = '\SysMacro\AutomationManager\AutomationManagerExtensions';
#if PluginType == "Hexagon"
  IsHexagonPlugin = True;
#else
  IsHexagonPlugin = False;
#endif

var
  AcamVers: TArrayOfString;    // installed versions in range, newest first
  AcamDirs: TArrayOfString;    // their install folders, no trailing backslash
  AcamSel: array of Boolean;   // ticked on the version page (Hexagon plugins only)
  LicomdirExtensions: String;  // <LICOMDIR>\AutomationManagerExtensions (Customer plugins only)
  VersionPage: TWizardPage;
  VersionList: TNewCheckListBox;

// Install folder of an ALPHACAM major version, or '' if it isn't installed.
function FindAcamInstallDir(Ver: String): String;
var
  S: String;
begin
  Result := '';
  if RegQueryStringValue(HKLM64, HexagonKey + '\ALPHACAM_' + Ver, 'ProgramPath', S) and (S <> '') then
    Result := S
  else if RegQueryStringValue(HKLM64, HexagonKey + '\ALPHACAM\' + Ver + '\installation', '', S) then
    Result := S;
  Result := RemoveBackslashUnlessRoot(Trim(Result));
  if (Result <> '') and not FileExists(Result + '\Acam.exe') then
    Result := '';
end;

function IndexOfVersion(Ver: String): Integer;
var
  I: Integer;
begin
  Result := -1;
  for I := 0 to GetArrayLength(AcamVers) - 1 do
    if AcamVers[I] = Ver then
    begin
      Result := I;
      Exit;
    end;
end;

// Check: for every per-version [Files] entry.
function VersionSelected(Ver: String): Boolean;
var
  I: Integer;
begin
  I := IndexOfVersion(Ver);
  Result := (I >= 0) and AcamSel[I];
end;

// {code:AcamExtensionsDir|<ver>} -> <ALPHACAM install>\SysMacro\AutomationManager\AutomationManagerExtensions
function AcamExtensionsDir(Ver: String): String;
var
  I: Integer;
begin
  I := IndexOfVersion(Ver);
  if I >= 0 then
    Result := AcamDirs[I] + ExtensionsSubDir
  else
    Result := ExpandConstant('{tmp}');   // not used: the entry's Check is False
end;

// {code:GetLicomdirExtensionsDir} -> <LICOMDIR>\AutomationManagerExtensions
function GetLicomdirExtensionsDir(Param: String): String;
begin
  Result := LicomdirExtensions;
end;

function ShimPath(I: Integer): String;
begin
  Result := AcamDirs[I] + ExtensionsSubDir + '\{#PluginFolder}\{#ShimFile}';
end;

function AnySelected(): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 0 to GetArrayLength(AcamSel) - 1 do
    if AcamSel[I] then
      Result := True;
end;

// /VERSIONS=ALL or /VERSIONS=2025,2026 first. Otherwise the versions that
// already have the shim (upgrade). Otherwise all versions.
procedure ApplyDefaultSelection;
var
  I, J: Integer;
  Param: String;
  Parts: TArrayOfString;
begin
  Param := Trim(ExpandConstant('{param:VERSIONS|}'));
  if Param <> '' then
  begin
    Parts := StringSplit(Param, [','], stExcludeEmpty);
    for I := 0 to GetArrayLength(AcamVers) - 1 do
    begin
      AcamSel[I] := CompareText(Param, 'ALL') = 0;
      for J := 0 to GetArrayLength(Parts) - 1 do
        if Trim(Parts[J]) = AcamVers[I] then
          AcamSel[I] := True;
    end;
    Exit;
  end;

  for I := 0 to GetArrayLength(AcamVers) - 1 do
    AcamSel[I] := FileExists(ShimPath(I));
  if not AnySelected() then
    for I := 0 to GetArrayLength(AcamVers) - 1 do
      AcamSel[I] := True;
end;

function InitializeSetup(): Boolean;
var
  V, N: Integer;
  Dir, S: String;
begin
  Result := False;

  N := 0;
  for V := {#MaxAcamVer} downto {#MinAcamVer} do
  begin
    Dir := FindAcamInstallDir(IntToStr(V));
    if Dir <> '' then
    begin
      SetArrayLength(AcamVers, N + 1);
      SetArrayLength(AcamDirs, N + 1);
      AcamVers[N] := IntToStr(V);
      AcamDirs[N] := Dir;
      N := N + 1;
    end;
  end;
  if N = 0 then
  begin
    SuppressibleMsgBox('{#PluginName} needs ALPHACAM {#MinAcamVer} or later, and no supported ALPHACAM version was found on this computer.',
      mbCriticalError, MB_OK, IDOK);
    Exit;
  end;

  if not IsHexagonPlugin then
  begin
    if not RegQueryStringValue(HKLM64, HexagonKey + '\ALPHACAM\ALPHACAM\LICOMDIR', '', S) or (Trim(S) = '') then
    begin
      SuppressibleMsgBox('The ALPHACAM LICOMDIR folder could not be found in the registry ' +
        '(HKLM\' + HexagonKey + '\ALPHACAM\ALPHACAM\LICOMDIR).', mbCriticalError, MB_OK, IDOK);
      Exit;
    end;
    // The registry holds the parent folder, for example C:\ALPHACAM\
    LicomdirExtensions := AddBackslash(Trim(S)) + 'LICOMDIR\AutomationManagerExtensions';
  end;

  SetArrayLength(AcamSel, N);
  if IsHexagonPlugin then
  begin
    ApplyDefaultSelection;
    if not AnySelected() then
    begin
      SuppressibleMsgBox('None of the ALPHACAM versions given in /VERSIONS are installed.', mbCriticalError, MB_OK, IDOK);
      Exit;
    end;
  end;

  Result := True;
end;

// Item 0 is "All installed versions". Items 1..N are the versions.
procedure VersionListClickCheck(Sender: TObject);
var
  I: Integer;
  All: Boolean;
begin
  if VersionList.ItemIndex = 0 then
  begin
    for I := 1 to VersionList.Items.Count - 1 do
      VersionList.Checked[I] := VersionList.Checked[0];
  end
  else
  begin
    All := True;
    for I := 1 to VersionList.Items.Count - 1 do
      if not VersionList.Checked[I] then
        All := False;
    VersionList.Checked[0] := All;
  end;
end;

// Customer plugins have no version page: every ALPHACAM that uses this LICOMDIR sees the extension.
procedure InitializeWizard;
var
  I: Integer;
  All: Boolean;
begin
  if not IsHexagonPlugin then
    Exit;
  VersionPage := CreateCustomPage(wpWelcome, 'Select ALPHACAM Versions',
    'Choose the ALPHACAM versions whose Automation Manager should offer {#PluginName}.');

  VersionList := TNewCheckListBox.Create(VersionPage);
  VersionList.Parent := VersionPage.Surface;
  VersionList.Left := 0;
  VersionList.Top := 0;
  VersionList.Width := VersionPage.SurfaceWidth;
  VersionList.Height := VersionPage.SurfaceHeight;
  VersionList.OnClickCheck := @VersionListClickCheck;

  All := True;
  for I := 0 to GetArrayLength(AcamSel) - 1 do
    if not AcamSel[I] then
      All := False;
  VersionList.AddCheckBox('All installed versions', '', 0, All, True, False, False, nil);
  for I := 0 to GetArrayLength(AcamVers) - 1 do
    VersionList.AddCheckBox('ALPHACAM ' + AcamVers[I], AcamDirs[I], 0, AcamSel[I], True, False, False, nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  I: Integer;
begin
  Result := True;
  if (VersionPage <> nil) and (CurPageID = VersionPage.ID) then
  begin
    for I := 0 to GetArrayLength(AcamVers) - 1 do
      AcamSel[I] := VersionList.Checked[I + 1];
    if not AnySelected() then
    begin
      MsgBox('Select at least one ALPHACAM version.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo,
  MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
var
  I: Integer;
begin
  Result := 'Install {#PluginName} {#PluginVersion} into:' + NewLine +
    Space + ExpandConstant('{app}') + NewLine;
  if IsHexagonPlugin then
  begin
    Result := Result + NewLine + 'Add it to Automation Manager in:' + NewLine;
    for I := 0 to GetArrayLength(AcamVers) - 1 do
      if AcamSel[I] then
        Result := Result + Space + 'ALPHACAM ' + AcamVers[I] + ':  ' + AcamDirs[I] + ExtensionsSubDir + '\{#PluginFolder}' + NewLine;
  end;
end;

// 64-bit RegAsm of .NET Framework 4, /codebase: the DLL is not in the GAC.
function RunRegAsm(Params: String): Boolean;
var
  Code: Integer;
begin
  Result := Exec(ExpandConstant('{dotnet4064}\RegAsm.exe'), '/nologo ' + Params, '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
  Log('RegAsm ' + Params + ' -> exit code ' + IntToStr(Code));
end;

// AfterInstall of MainDll. An exception here stops the installation and rolls it back.
procedure RegisterExtension;
begin
  if not RunRegAsm('/codebase "' + ExpandConstant('{app}\{#MainDll}') + '"') then
    RaiseException('{#MainDll} could not be registered for COM (RegAsm failed). See the setup log.');
end;

// Re-run with fewer versions ticked: remove the shim from the unticked versions.
procedure CurStepChanged(CurStep: TSetupStep);
var
  I: Integer;
begin
  if (CurStep <> ssPostInstall) or not IsHexagonPlugin then
    Exit;
  for I := 0 to GetArrayLength(AcamVers) - 1 do
    if not AcamSel[I] and FileExists(ShimPath(I)) then
      DelTree(ExtractFileDir(ShimPath(I)), True, True, True);
end;

// Unregister before the files are removed.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    RunRegAsm('/unregister "' + ExpandConstant('{app}\{#MainDll}') + '"');
end;
