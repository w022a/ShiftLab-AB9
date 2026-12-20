@echo off
cd /d "%~dp0"
"%SystemRoot%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File ".\Verify.ps1"
if errorlevel 1 echo Check failed. Do not install.
pause
