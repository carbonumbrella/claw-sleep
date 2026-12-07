; Installer for ClawSleep (Inno Setup 6). Built by ..\build.cmd.
; Per-user install (no admin required). Uses built-in .NET Framework 4.8 on Windows 10/11.

#define AppName "ClawSleep"
#define AppExe "ClawSleep.exe"
#define AppVersion GetVersionNumbersString("..\publish\ClawSleep.exe")

[Setup]
AppId={{4C7A91E2-8B35-4D6F-A21C-9E5F7B1D3A08}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=carbonumbrella
AppComments={cm:AppComments}
DefaultDirName={localappdata}\Programs\ClawSleep
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
OutputDir=..\publish\installer
OutputBaseFilename=ClawSleep-Setup-{#AppVersion}
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/ultra
SolidCompression=yes
WizardStyle=modern
WizardSizePercent=100
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=no

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ru.AppComments=Управление режимами сна, гибернацией и источниками пробуждения для MSI Claw
ru.TaskAutostart=Проверять настройки сна и таймеры пробуждения при входе в Windows
ru.TaskGroupExtra=Дополнительно:
ru.TaskDesktop=Создать ярлык на рабочем столе
ru.RunOpen=Открыть ClawSleep
en.AppComments=Sleep profiles, hibernation timers, and wake source guard for MSI Claw
en.TaskAutostart=Check sleep policy and wake sources at Windows logon
en.TaskGroupExtra=Additional options:
en.TaskDesktop=Create desktop shortcut
en.RunOpen=Launch ClawSleep

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"; GroupDescription: "{cm:TaskGroupExtra}"
Name: "desktopicon"; Description: "{cm:TaskDesktop}"; GroupDescription: "{cm:TaskGroupExtra}"

[Files]
Source: "..\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\publish\{#AppExe}.config"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Parameters: "--set-autostart on"; Tasks: autostart; Flags: runhidden waituntilterminated
Filename: "{app}\{#AppExe}"; Parameters: "--set-autostart off"; Tasks: not autostart; Flags: runhidden waituntilterminated
Filename: "{app}\{#AppExe}"; Parameters: "--apply"; Tasks: autostart; Flags: runhidden waituntilterminated
Filename: "{app}\{#AppExe}"; Description: "{cm:RunOpen}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\{#AppExe}"; Parameters: "--quit"; RunOnceId: "QuitApp"; Flags: runhidden waituntilterminated
Filename: "{app}\{#AppExe}"; Parameters: "--set-autostart off"; RunOnceId: "RemoveTask"; Flags: runhidden waituntilterminated
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -Command ""Get-CimInstance Win32_Process | Where-Object {{ $_.ExecutablePath -like '{app}\*' } | ForEach-Object {{ Stop-Process -Id $_.ProcessId -Force }; Start-Sleep -Milliseconds 300"""; RunOnceId: "KillApp"; Flags: runhidden waituntilterminated

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\ClawSleep"
Type: dirifempty; Name: "{app}"

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := '';
  Exec(ExpandConstant('{app}\{#AppExe}'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(250);
end;
