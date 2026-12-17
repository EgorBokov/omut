@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0.." || exit /b 1
for /f "tokens=2" %%v in ('findstr /b "m_EditorVersion:" ProjectSettings\ProjectVersion.txt') do set "version=%%v"
if not defined UNITY_EDITOR set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\%version%\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" (
    echo Unity not found. Set UNITY_EDITOR to the full path of Unity.exe for %version%.
    exit /b 1
)
if not exist "Builds" mkdir "Builds"
set "log=%CD%\Builds\Windows.log"
echo Building OMUT for Windows x64. Log "%log%"
type nul > "%log%" || exit /b 1
start "" /wait "%UNITY_EDITOR%" -batchmode -quit -nographics -projectPath "%CD%" -buildTarget Win64 -executeMethod OmutBuild.Windows -logFile "%log%"
if errorlevel 1 goto failed
findstr /c:"OMUT BUILT" "%log%" >nul || goto failed
if not exist "Builds\Windows\Omut.exe" goto failed
echo Built "%CD%\Builds\Windows\Omut.exe"
exit /b 0
:failed
echo Build failed. See "%log%"
exit /b 1
