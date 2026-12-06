@echo off
rem Double-click to play the built Windows game.
rem The build is not in git: it is made in Unity (menu Drakepg, Build Windows) and stays on this PC,
rem in unity\Build\Windows of the checkout that built it.
set "GAME=%~dp0.claude\worktrees\unity-port\unity\Build\Windows\drakepg.exe"
if not exist "%GAME%" set "GAME=%~dp0unity\Build\Windows\drakepg.exe"
if not exist "%GAME%" (
  echo No Windows build found. Make one in Unity: menu Drakepg, Build Windows.
  pause
  exit /b 1
)
start "" "%GAME%"
