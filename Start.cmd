@echo off
if not exist "%~dp0Shijing.exe" powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1"
if exist "%~dp0Shijing.exe" start "" "%~dp0Shijing.exe"
