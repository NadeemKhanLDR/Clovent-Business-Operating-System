; ==============================================================================
; Clovent Business Operating System (CBOS) - Production Installer Script
; Release Target: 1.3.0 (win-x64 Release Candidate Pilot Deployment)
; Technology: Inno Setup 6 (Native 64-bit, elevated, prerequisite-chained)
; ==============================================================================

#define MyAppName "Clovent Business Operating System"
#define MyAppVersion "1.3.0"
#define MyAppPublisher "Clovent"
#define MyAppExeName "Clovent.Desktop.exe"
#define MyAppId "{{C107E47D-CB05-47F1-9BD7-A107CB052026}}"
#define SqlExpressVersion "16.0.1000.6"
#define SqlExpressExpectedSha256 "2e61c8bbde6021f9026c54ad9db4bbb1227e68761d4c00a6a50a2c70fe7afe05"

#ifndef PublishDir
  #define PublishDir "..\..\artifacts\release\Clovent.BusinessOperatingSystem-win-x64"
#endif
#ifndef ProvisionerDir
  #define ProvisionerDir "..\Clovent.Installer.Provisioner\bin\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\artifacts\installer"
#endif
#ifndef CommitSha
  #define CommitSha "dev"
#endif

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Clovent\Business Operating System
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir={#OutputDir}
OutputBaseFilename=Clovent.BusinessOperatingSystem-{#MyAppVersion}-Setup
VersionInfoVersion={#MyAppVersion}.0
VersionInfoProductVersion={#MyAppVersion}
VersionInfoTextVersion={#CommitSha}
VersionInfoDescription={#MyAppName} {#MyAppVersion} ({#CommitSha})
UninstallDisplayIcon={app}\Clovent.Desktop.exe
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
WizardStyle=modern
DisableDirPage=no
DisableProgramGroupPage=yes
DisableReadyPage=no
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Dirs]
; Protected shared storage with least-privilege NTFS ACLs
; Sensitive stores (Config, License, State): Admins/SYSTEM Full Control, standard Users Read-Only
Name: "{commonappdata}\Clovent\BusinessOperatingSystem"; Permissions: system-full admins-full users-readexec
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\Config"; Permissions: system-full admins-full users-readexec
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\License"; Permissions: system-full admins-full users-readexec
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\State"; Permissions: system-full admins-full users-readexec

; Operational stores (Logs, ContinuityJournal, OperationalCache, CartCheckpoints, PrintJobs): Admins/SYSTEM Full Control, standard Users Modify
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\Logs"; Permissions: system-full admins-full users-modify
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\ContinuityJournal"; Permissions: system-full admins-full users-modify
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\OperationalCache"; Permissions: system-full admins-full users-modify
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\CartCheckpoints"; Permissions: system-full admins-full users-modify
Name: "{commonappdata}\Clovent\BusinessOperatingSystem\PrintJobs"; Permissions: system-full admins-full users-modify

[Files]
; 1. Main application payload (Self-contained .NET 10 win-x64 release binaries)
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; 2. Configuration reference templates for administrators
Source: "templates\*"; DestDir: "{app}\templates"; Flags: ignoreversion recursesubdirs createallsubdirs

; 3. Internal silent database provisioner CLI (Single-file win-x64 extracted to {tmp} and deleted on setup completion)
Source: "{#ProvisionerDir}\Clovent.Installer.Provisioner.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Resources\cbos.ico"
Name: "{autoprograms}\{#MyAppName}\Support Diagnostics"; Filename: "{app}\{#MyAppExeName}"; Parameters: "--diagnostics"; IconFilename: "{app}\Resources\cbos.ico"
Name: "{autoprograms}\{#MyAppName}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Resources\cbos.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
var
  DetectedSqlInstance: String;
  DetectedSqlServer: String;
  SqlNeedsInstall: Boolean;
  IsUpgradeMode: Boolean;

// Helper: Append line to installer log file in %ProgramData%\Clovent\BusinessOperatingSystem\Logs
procedure LogInstallerMessage(Msg: String);
var
  LogDir, LogFile, TimeStamp: String;
begin
  LogDir := ExpandConstant('{commonappdata}\Clovent\BusinessOperatingSystem\Logs');
  ForceDirectories(LogDir);
  LogFile := LogDir + '\Setup-{#MyAppVersion}.log';
  TimeStamp := GetDateTimeString('yyyy-mm-dd hh:nn:ss', '-', ':');
  SaveStringToFile(LogFile, '[' + TimeStamp + '] ' + Msg + #13#10, True);
  Log(Msg);
end;

// Helper: Check if a Windows Service is running via sc.exe query
function IsServiceRunning(ServiceName: String): Boolean;
var
  ResultCode: Integer;
  TempFile: String;
  Output: AnsiString;
begin
  TempFile := ExpandConstant('{tmp}\sc_' + ServiceName + '.txt');
  ResultCode := -1;
  Exec(ExpandConstant('{cmd}'), '/c sc query "' + ServiceName + '" > "' + TempFile + '" 2>&1', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  if (ResultCode = 0) and FileExists(TempFile) then
  begin
    LoadStringFromFile(TempFile, Output);
    DeleteFile(TempFile);
    Result := (Pos('RUNNING', String(Output)) > 0);
  end
  else
    Result := False;
end;

// Helper: Check if a Windows Service exists
function DoesServiceExist(ServiceName: String): Boolean;
var
  ResultCode: Integer;
  TempFile: String;
  Output: AnsiString;
begin
  TempFile := ExpandConstant('{tmp}\sc_exist_' + ServiceName + '.txt');
  ResultCode := -1;
  Exec(ExpandConstant('{cmd}'), '/c sc query "' + ServiceName + '" > "' + TempFile + '" 2>&1', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  if FileExists(TempFile) then
  begin
    LoadStringFromFile(TempFile, Output);
    DeleteFile(TempFile);
    Result := (Pos('1060', String(Output)) = 0); // 1060 means ERROR_SERVICE_DOES_NOT_EXIST
  end
  else
    Result := False;
end;

// Helper: Start a Windows Service and wait up to 30 seconds
function EnsureServiceStarted(ServiceName: String): Boolean;
var
  ResultCode, Attempts: Integer;
begin
  if IsServiceRunning(ServiceName) then
  begin
    Result := True;
    Exit;
  end;

  LogInstallerMessage('Starting service: ' + ServiceName + '...');
  Exec('net.exe', 'start "' + ServiceName + '"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

  for Attempts := 1 to 15 do
  begin
    Sleep(2000);
    if IsServiceRunning(ServiceName) then
    begin
      LogInstallerMessage('Service ' + ServiceName + ' is now RUNNING.');
      Result := True;
      Exit;
    end;
  end;

  Result := IsServiceRunning(ServiceName);
end;

// Detect existing compatible local SQL Server instance
function DetectSqlServer(): Boolean;
var
  Names: TArrayOfString;
  I: Integer;
  Inst: String;
begin
  DetectedSqlInstance := '';
  DetectedSqlServer := '';

  LogInstallerMessage('Scanning local system for compatible Microsoft SQL Server instances...');

  // 1. Check registry instance names
  if RegGetValueNames(HKEY_LOCAL_MACHINE, 'SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL', Names) then
  begin
    // Check CLOVENT named instance first
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      Inst := Names[I];
      if CompareText(Inst, 'CLOVENT') = 0 then
      begin
        DetectedSqlInstance := 'CLOVENT';
        DetectedSqlServer := '.\CLOVENT';
        LogInstallerMessage('Found dedicated instance: ' + DetectedSqlServer);
        EnsureServiceStarted('MSSQL$CLOVENT');
        Result := True;
        Exit;
      end;
    end;

    // Check default MSSQLSERVER instance
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      Inst := Names[I];
      if CompareText(Inst, 'MSSQLSERVER') = 0 then
      begin
        DetectedSqlInstance := 'MSSQLSERVER';
        DetectedSqlServer := '(local)';
        LogInstallerMessage('Found default instance: ' + DetectedSqlServer);
        EnsureServiceStarted('MSSQLSERVER');
        Result := True;
        Exit;
      end;
    end;

    // Check standard SQLEXPRESS instance
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      Inst := Names[I];
      if CompareText(Inst, 'SQLEXPRESS') = 0 then
      begin
        DetectedSqlInstance := 'SQLEXPRESS';
        DetectedSqlServer := '.\SQLEXPRESS';
        LogInstallerMessage('Found express instance: ' + DetectedSqlServer);
        EnsureServiceStarted('MSSQL$SQLEXPRESS');
        Result := True;
        Exit;
      end;
    end;

    // Any other registered instance
    if GetArrayLength(Names) > 0 then
    begin
      Inst := Names[0];
      DetectedSqlInstance := Inst;
      DetectedSqlServer := '.\' + Inst;
      LogInstallerMessage('Found local SQL instance: ' + DetectedSqlServer);
      EnsureServiceStarted('MSSQL$' + Inst);
      Result := True;
      Exit;
    end;
  end;

  // 2. Service fallback check
  if DoesServiceExist('MSSQL$CLOVENT') then
  begin
    DetectedSqlInstance := 'CLOVENT';
    DetectedSqlServer := '.\CLOVENT';
    EnsureServiceStarted('MSSQL$CLOVENT');
    Result := True;
    Exit;
  end;

  if DoesServiceExist('MSSQLSERVER') then
  begin
    DetectedSqlInstance := 'MSSQLSERVER';
    DetectedSqlServer := '(local)';
    EnsureServiceStarted('MSSQLSERVER');
    Result := True;
    Exit;
  end;

  if DoesServiceExist('MSSQL$SQLEXPRESS') then
  begin
    DetectedSqlInstance := 'SQLEXPRESS';
    DetectedSqlServer := '.\SQLEXPRESS';
    EnsureServiceStarted('MSSQL$SQLEXPRESS');
    Result := True;
    Exit;
  end;

  LogInstallerMessage('No local SQL Server instance detected.');
  Result := False;
end;

// Download and install SQL Server 2022 Express silently
function InstallSqlServerExpress(): Boolean;
var
  SqlSetupPath, SqlParams: String;
  ResultCode: Integer;
  DownloadUrl, TempSqlExe, ActualSha256: String;
begin
  LogInstallerMessage('Initiating automatic SQL Server Express installation...');

  // 1. Look for pre-staged installer beside Setup.exe
  SqlSetupPath := ExpandConstant('{src}\SQLEXPR_x64_ENU.exe');
  if not FileExists(SqlSetupPath) then
    SqlSetupPath := ExpandConstant('{src}\prerequisites\SQLEXPR_x64_ENU.exe');

  if not FileExists(SqlSetupPath) then
  begin
    // 2. Download from official Microsoft CDN
    DownloadUrl := 'https://download.microsoft.com/download/3/8/d/38de7036-2433-4207-8eae-06e247e17b25/SQLEXPR_x64_ENU.exe';
    TempSqlExe := ExpandConstant('{tmp}\SQLEXPR_x64_ENU.exe');
    LogInstallerMessage('Downloading Microsoft SQL Server 2022 Express ({#SqlExpressVersion}) from official CDN: ' + DownloadUrl);

    WizardForm.StatusLabel.Caption := 'Downloading Microsoft SQL Server 2022 Express...';
    try
      DownloadTemporaryFile(DownloadUrl, 'SQLEXPR_x64_ENU.exe', '', nil);
      if not FileExists(TempSqlExe) then
      begin
        LogInstallerMessage('ERROR: DownloadTemporaryFile returned without creating expected file: ' + TempSqlExe);
        MsgBox('Failed to download Microsoft SQL Server Express installer (downloaded file not found).' + #13#10 +
               'Please ensure an internet connection is available, or place SQLEXPR_x64_ENU.exe in the installer folder and run setup again.',
               mbError, MB_OK);
        Result := False;
        Exit;
      end;
      SqlSetupPath := TempSqlExe;
      LogInstallerMessage('SQL Server Express downloaded successfully.');
    except
      LogInstallerMessage('ERROR: Failed to download SQL Server Express from Microsoft CDN: ' + GetExceptionMessage);
      MsgBox('Failed to download Microsoft SQL Server Express installer.' + #13#10 +
             'Please ensure an internet connection is available, or place SQLEXPR_x64_ENU.exe in the installer folder and run setup again.',
             mbError, MB_OK);
      Result := False;
      Exit;
    end;
  end
  else
  begin
    LogInstallerMessage('Using local offline SQL Server Express installer: ' + SqlSetupPath);
  end;

  // 2b. Verify file existence and pinned SHA-256 checksum before executing prerequisite installer
  if not FileExists(SqlSetupPath) then
  begin
    LogInstallerMessage('ERROR: SQL Server Express installer file not found before SHA-256 verification: ' + SqlSetupPath);
    MsgBox('SQL Server Express installer file could not be found for integrity verification:' + #13#10 +
           SqlSetupPath + #13#10 +
           'Installation has been aborted.',
           mbError, MB_OK);
    Result := False;
    Exit;
  end;

  WizardForm.StatusLabel.Caption := 'Verifying SQL Server Express installer integrity (SHA-256)...';
  ActualSha256 := Lowercase(GetSHA256OfFile(SqlSetupPath));
  LogInstallerMessage('SQL Server Express SHA-256: ' + ActualSha256 + ' (Expected: {#SqlExpressExpectedSha256})');
  if CompareText(ActualSha256, '{#SqlExpressExpectedSha256}') <> 0 then
  begin
    LogInstallerMessage('ERROR: SQL Server Express SHA-256 mismatch! Expected {#SqlExpressExpectedSha256}, got ' + ActualSha256);
    if CompareText(SqlSetupPath, ExpandConstant('{tmp}\SQLEXPR_x64_ENU.exe')) = 0 then
    begin
      DeleteFile(SqlSetupPath);
    end;
    MsgBox('SQL Server Express installer integrity verification failed (SHA-256 checksum mismatch).' + #13#10 +
           'Expected: {#SqlExpressExpectedSha256}' + #13#10 +
           'Actual:   ' + ActualSha256 + #13#10 +
           'Installation has been aborted for security.',
           mbError, MB_OK);
    Result := False;
    Exit;
  end;
  LogInstallerMessage('SQL Server Express SHA-256 checksum verified successfully.');

  // 3. Execute silent installation
  WizardForm.StatusLabel.Caption := 'Installing Microsoft SQL Server Express (Instance: CLOVENT)...';
  SqlParams := '/QS /ACTION=Install /FEATURES=SQLEngine /INSTANCENAME=CLOVENT ' +
               '/SQLSVCSTARTUPTYPE=Automatic /SQLSYSADMINACCOUNTS="BUILTIN\Administrators" ' +
               '/TCPENABLED=0 /NPENABLED=1 /IACCEPTSQLSERVERLICENSETERMS';

  LogInstallerMessage('Executing SQL Server Express setup: ' + SqlSetupPath + ' ' + SqlParams);
  ResultCode := -1;
  if not Exec(SqlSetupPath, SqlParams, '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
  begin
    LogInstallerMessage('ERROR: Failed to launch SQL Server setup executable.');
    Result := False;
    Exit;
  end;

  LogInstallerMessage('SQL Server setup process completed with exit code: ' + IntToStr(ResultCode));
  if (ResultCode <> 0) and (ResultCode <> 3010) then // 3010 = ERROR_SUCCESS_REBOOT_REQUIRED
  begin
    LogInstallerMessage('ERROR: SQL Server Express setup reported failure code: ' + IntToStr(ResultCode));
    MsgBox('Microsoft SQL Server Express installation failed (Exit code: ' + IntToStr(ResultCode) + ').' + #13#10 +
           'Please check Windows Event Log and installer logs for details.', mbError, MB_OK);
    Result := False;
    Exit;
  end;

  // 4. Verify and start service
  Sleep(3000);
  if not EnsureServiceStarted('MSSQL$CLOVENT') then
  begin
    LogInstallerMessage('ERROR: Service MSSQL$CLOVENT could not be started after installation.');
    Result := False;
    Exit;
  end;

  DetectedSqlInstance := 'CLOVENT';
  DetectedSqlServer := '.\CLOVENT';
  LogInstallerMessage('SQL Server Express installed and verified on ' + DetectedSqlServer);
  Result := True;
end;

// Provision database using Clovent.Installer.Provisioner.exe
function ProvisionDatabase(): Boolean;
var
  ProvDir, ProvExe, ProvParams, ProvLog, FailureReason: String;
  ResultCode: Integer;
begin
  WizardForm.StatusLabel.Caption := 'Provisioning database schemas and applying migrations...';
  LogInstallerMessage('Executing production database provisioning service...');

  ProvDir := ExpandConstant('{tmp}');
  ProvExe := ProvDir + '\Clovent.Installer.Provisioner.exe';
  ProvLog := ExpandConstant('{commonappdata}\Clovent\BusinessOperatingSystem\Logs\installer-provisioning.log');

  LogInstallerMessage('Provisioner executable: ' + ProvExe);
  LogInstallerMessage('Provisioner working directory: ' + ProvDir);
  LogInstallerMessage('Provisioner target server: ' + DetectedSqlServer);
  LogInstallerMessage('Provisioner target log file: ' + ProvLog);

  if not FileExists(ProvExe) then
  begin
    FailureReason := 'Database provisioner executable was not found at: ' + ProvExe;
    LogInstallerMessage('ERROR: ' + FailureReason);
    MsgBox('CBOS database provisioning component could not start.' + #13#10 +
           FailureReason, mbError, MB_OK);
    Result := False;
    Exit;
  end;

  if IsUpgradeMode then
  begin
    ProvParams := Format('--server "%s" --database "Clovent_BusinessOperatingSystem" --auth windows --upgrade --log-file "%s"', [DetectedSqlServer, ProvLog]);
  end
  else
  begin
    ProvParams := Format('--server "%s" --database "Clovent_BusinessOperatingSystem" --auth windows --provision --log-file "%s"', [DetectedSqlServer, ProvLog]);
  end;

  LogInstallerMessage('Running: ' + ProvExe + ' ' + ProvParams);
  ResultCode := -1;
  if not Exec(ProvExe, ProvParams, ProvDir, SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    FailureReason := 'Failed to launch database provisioner executable. System error: ' + SysErrorMessage(ResultCode);
    LogInstallerMessage('ERROR: ' + FailureReason);
    MsgBox('CBOS database provisioning component could not start.' + #13#10 +
           'Executable: ' + ProvExe + #13#10 +
           FailureReason, mbError, MB_OK);
    Result := False;
    Exit;
  end;

  LogInstallerMessage('Database provisioner process completed with exit code: ' + IntToStr(ResultCode));

  if ResultCode <> 0 then
  begin
    case ResultCode of
      -2147450726, -2147450750:
        FailureReason := 'CBOS database provisioning component could not start due to a missing .NET host or runtime dependency (Exit code: ' + IntToStr(ResultCode) + ').';
      1:
        FailureReason := 'Could not establish connection to SQL Server instance ''' + DetectedSqlServer + ''' (Exit code: 1).';
      2:
        FailureReason := 'Database creation failed for ''Clovent_BusinessOperatingSystem'' (Exit code: 2).';
      3:
        FailureReason := 'Database schema migrations or payment method seeding failed (Exit code: 3).';
      4:
        FailureReason := 'Database schema compatibility validation failed (Exit code: 4).';
      5:
        FailureReason := 'Pre-upgrade database backup failed; upgrade was aborted safely without modifying schema (Exit code: 5).';
      99:
        FailureReason := 'Fatal unhandled exception occurred during database provisioning (Exit code: 99).';
    else
      FailureReason := 'Database provisioning failed (Exit code: ' + IntToStr(ResultCode) + ').';
    end;

    LogInstallerMessage('ERROR: ' + FailureReason);

    if FileExists(ProvLog) then
    begin
      MsgBox(FailureReason + #13#10 +
             'Details have been logged to:' + #13#10 +
             ProvLog, mbError, MB_OK);
    end
    else
    begin
      MsgBox(FailureReason + #13#10 +
             'The provisioning component terminated before creating the log file at:' + #13#10 +
             ProvLog, mbError, MB_OK);
    end;

    Result := False;
    Exit;
  end;

  LogInstallerMessage('Database provisioning, EF Core migrations, and PaymentMethodSeeder verified successfully.');
  Result := True;
end;

// Helper: Compare dotted numeric version strings (e.g. '1.3.0' vs '1.2.2').
// Strips any '+build' or '-prerelease' suffix before comparing.
// Returns -1 if V1 < V2, 0 if equal, 1 if V1 > V2.
function CompareDotVersions(V1, V2: String): Integer;
var
  P1, P2, Num1, Num2, DotPos: Integer;
  S1, S2, Part1, Part2: String;
begin
  S1 := Trim(V1);
  S2 := Trim(V2);

  P1 := Pos('+', S1);
  if P1 > 0 then S1 := Copy(S1, 1, P1 - 1);
  P1 := Pos('-', S1);
  if P1 > 0 then S1 := Copy(S1, 1, P1 - 1);

  P2 := Pos('+', S2);
  if P2 > 0 then S2 := Copy(S2, 1, P2 - 1);
  P2 := Pos('-', S2);
  if P2 > 0 then S2 := Copy(S2, 1, P2 - 1);

  Result := 0;
  while (S1 <> '') or (S2 <> '') do
  begin
    DotPos := Pos('.', S1);
    if DotPos > 0 then
    begin
      Part1 := Copy(S1, 1, DotPos - 1);
      Delete(S1, 1, DotPos);
    end
    else
    begin
      Part1 := S1;
      S1 := '';
    end;

    DotPos := Pos('.', S2);
    if DotPos > 0 then
    begin
      Part2 := Copy(S2, 1, DotPos - 1);
      Delete(S2, 1, DotPos);
    end
    else
    begin
      Part2 := S2;
      S2 := '';
    end;

    Num1 := StrToIntDef(Trim(Part1), 0);
    Num2 := StrToIntDef(Trim(Part2), 0);

    if Num1 < Num2 then
    begin
      Result := -1;
      Exit;
    end
    else if Num1 > Num2 then
    begin
      Result := 1;
      Exit;
    end;
  end;
end;

function InitializeSetup(): Boolean;
var
  PrevVersion: String;
begin
  LogInstallerMessage('================================================================================');
  LogInstallerMessage('CLOVENT BUSINESS OPERATING SYSTEM - SETUP INITIALIZING (Version {#MyAppVersion})');
  LogInstallerMessage('OS Version: ' + GetWindowsVersionString);
  LogInstallerMessage('================================================================================');

  // Detect whether CBOS is already installed:
  // With MyAppId="{{C107E47D-CB05-47F1-9BD7-A107CB052026}}", Inno Setup unescapes leading {{ to { while preserving trailing }},
  // creating the Uninstall key "{C107E47D-CB05-47F1-9BD7-A107CB052026}}_is1".
  if RegQueryStringValue(HKEY_LOCAL_MACHINE, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{C107E47D-CB05-47F1-9BD7-A107CB052026}}_is1', 'DisplayVersion', PrevVersion) or
     RegQueryStringValue(HKEY_LOCAL_MACHINE, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{C107E47D-CB05-47F1-9BD7-A107CB052026}_is1', 'DisplayVersion', PrevVersion) then
  begin
    if (Trim(PrevVersion) <> '') and (CompareDotVersions(PrevVersion, '{#MyAppVersion}') > 0) then
    begin
      LogInstallerMessage('ERROR: Downgrade blocked. Installed version ' + PrevVersion + ' is newer than setup version {#MyAppVersion}.');
      MsgBox('A newer version of Clovent Business Operating System (' + PrevVersion + ') is already installed.' + #13#10 +
             'This installer ({#MyAppVersion}) cannot downgrade an existing installation.' + #13#10 +
             'Setup will now exit.',
             mbError, MB_OK);
      Result := False;
      Exit;
    end;

    IsUpgradeMode := True;
    LogInstallerMessage('Detected existing CBOS installation (Version: ' + PrevVersion + '). Running in UPGRADE/REINSTALL mode.');
  end
  else
  begin
    IsUpgradeMode := False;
    LogInstallerMessage('No previous CBOS installation detected. Running in FRESH INSTALLATION mode.');
  end;

  // Detect SQL Server
  if DetectSqlServer() then
  begin
    SqlNeedsInstall := False;
    LogInstallerMessage('Local SQL Server available: ' + DetectedSqlServer + ' (' + DetectedSqlInstance + ')');
  end
  else
  begin
    SqlNeedsInstall := True;
    LogInstallerMessage('No compatible SQL Server instance found. Setup will install SQL Server Express (CLOVENT).');
  end;

  Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
  begin
    LogInstallerMessage('Entering installation stage (ssInstall)...');

    // If SQL Server needs to be installed, install it prior to payload deployment
    if SqlNeedsInstall then
    begin
      if not InstallSqlServerExpress() then
      begin
        RaiseException('Setup cannot continue because SQL Server Express installation failed.');
      end;
      SqlNeedsInstall := False;
    end;
  end
  else if CurStep = ssPostInstall then
  begin
    LogInstallerMessage('Payload deployed to application folder. Proceeding with database provisioning...');

    // Run database provisioning, schema migrations, payment method seeding, and security configuration
    if not ProvisionDatabase() then
    begin
      RaiseException('Setup cannot continue because database provisioning failed.');
    end;

    LogInstallerMessage('Setup completed successfully.');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    // Policy: Preserve customer SQL database, backups, licenses, and configuration
    LogInstallerMessage('Uninstaller removed application binaries and shortcuts.');
    LogInstallerMessage('Customer database [Clovent_BusinessOperatingSystem] and %ProgramData% configurations remain preserved.');
  end;
end;
