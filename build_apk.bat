@echo off
setlocal
for %%I in ("%~dp0.") do set "PROJECT=%%~fI"
"C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -buildTarget Android -projectPath "%PROJECT%" -executeMethod BuildQuest.BuildAPK -logFile "%PROJECT%\build.log"
set "BUILD_EXIT=%ERRORLEVEL%"
if not "%BUILD_EXIT%"=="0" (
  echo Unity build failed with exit code %BUILD_EXIT%. See build.log.
  exit /b %BUILD_EXIT%
)
if not exist "%PROJECT%\Builds\HOLLOW_LIVING_Quest3S.apk" (
  echo Unity returned success but APK was not found.
  exit /b 1
)
echo APK created: Builds\HOLLOW_LIVING_Quest3S.apk
exit /b 0