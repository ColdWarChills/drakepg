@echo off
setlocal
set "GAME=%~dp0.claude\worktrees\unity-port\unity\Build\Blocks\drakepg.exe"
if not exist "%GAME%" set "GAME=%~dp0unity\Build\Blocks\drakepg.exe"
if not exist "%GAME%" (
  echo Build the block fight first using Drakepg / Block fight / Build Windows.
  pause
  exit /b 1
)
start "" "%GAME%" -blocks
