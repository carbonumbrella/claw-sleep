@echo off
setlocal
cd /d "%~dp0"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_NOLOGO=1

dotnet build "src\ClawSleep.csproj" -c Release -p:DebugType=none -o "publish" || exit /b 1
echo Build OK: publish\ClawSleep.exe

if defined ISCC (
  "%ISCC%" "installer\ClawSleep.iss" || exit /b 1
  echo Installer OK: publish\installer\
) else (
  echo Inno Setup 6 not found, skipping installer build.
)
