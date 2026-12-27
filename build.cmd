@echo off
rem 构建 FlipClock：绕过 PowerShell 执行策略调用 build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
  echo.
  echo 构建失败
  pause
  exit /b 1
)
echo.
pause
