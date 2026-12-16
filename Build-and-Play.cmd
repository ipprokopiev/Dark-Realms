@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
if not exist "ProjectSettings\ProjectVersion.txt" goto missing
for /f "tokens=2" %%V in ('findstr /b "m_EditorVersion:" ProjectSettings\ProjectVersion.txt') do set "version=%%V"
set "editor=%ProgramFiles%\Unity\Hub\Editor\%version%\Editor\Unity.exe"
if defined UNITY_EDITOR_PATH set "editor=%UNITY_EDITOR_PATH%"
if exist "%editor%" goto build
echo Install Unity %version% with Windows build support in Unity Hub.
echo For a custom installation paste the full path to Unity.exe below.
set "editor="
set /p "editor=Unity.exe path: "
if not defined editor goto failed
set "editor=%editor:"=%"
if not exist "%editor%" goto missing
:build
set "DARK_REALMS_WINDOWS_OUTPUT=%CD%\Builds\Windows"
set "log=%CD%\Builds\unity-build.log"
if not exist "%DARK_REALMS_WINDOWS_OUTPUT%\" mkdir "%DARK_REALMS_WINDOWS_OUTPUT%" || goto failed
echo Building Dark Realms for Windows x64. First import may take several minutes.
echo Build log: "%log%"
start "" /wait "%editor%" -batchmode -nographics -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod DarkRealms.Editor.RavenwatchSceneBuilder.BuildWindows -logFile "%log%"
if errorlevel 1 goto failed
if not exist "%DARK_REALMS_WINDOWS_OUTPUT%\Dark Realms.exe" goto failed
if not exist "%DARK_REALMS_WINDOWS_OUTPUT%\UnityPlayer.dll" goto failed
if not exist "%DARK_REALMS_WINDOWS_OUTPUT%\Dark Realms_Data\globalgamemanagers" goto failed
start "" /d "%DARK_REALMS_WINDOWS_OUTPUT%" "%DARK_REALMS_WINDOWS_OUTPUT%\Dark Realms.exe"
popd
exit /b 0
:missing
echo Extract the complete project and check the Unity editor path.
:failed
echo Build failed. Close the project in Unity and check Unity Hub activation.
if defined log if exist "%log%" start "" notepad.exe "%log%"
pause
popd
exit /b 1
