@echo off
rem Double-click to play the built mask climb.
rem The build is not in git: it is made in Unity (menu Drakepg, Build Mask Climb (Windows)) and stays on this PC,
rem in unity\Build\MaskClimb of the checkout that built it. It starts with -dev: F8 opens the cheats, F1 to F7 the test looks. Other start options pass through.
set "GAME=%~dp0unity\Build\MaskClimb\MaskClimb.exe"
if not exist "%GAME%" (
  echo No mask climb build found. Make one in Unity: menu Drakepg, Build Mask Climb ^(Windows^).
  pause
  exit /b 1
)
start "" "%GAME%" -dev %*
