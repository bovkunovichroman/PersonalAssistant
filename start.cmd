@echo off
rem Double-clickable wrapper so start.ps1 runs without changing the execution policy.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0start.ps1" %*
