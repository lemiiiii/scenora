@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0InstallRuntime.ps1" -InstallRoot "%~dp0."
if errorlevel 1 (
  echo Runtime setup failed. See runtime-install.log and retry.
  pause
  exit /b 1
)
echo Ready. Open Shijing.exe to start Scenora.
pause
