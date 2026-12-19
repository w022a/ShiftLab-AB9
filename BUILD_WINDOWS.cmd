@echo off
setlocal
cd /d "%~dp0"
set "vswhere=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%vswhere%" goto missing
for /f "usebackq tokens=*" %%i in (`"%vswhere%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%i"
if not defined VSROOT goto missing
setlocal
call "%VSROOT%\Common7\Tools\VsDevCmd.bat" -arch=x64 -host_arch=x64
if errorlevel 1 goto failed
if not exist Rebuilt-x86\AB9Visibility mkdir Rebuilt-x86\AB9Visibility
pushd Rebuilt-x86\AB9Visibility || goto failed
cl /nologo /std:c++17 /EHsc /MT /O2 /utf-8 ..\..\Visibility\tests.cpp /Fe:PolicyTest.exe
if errorlevel 1 goto failed
PolicyTest.exe || goto failed
cl /nologo /std:c++17 /EHsc /MT /O2 /utf-8 ..\..\Visibility\probe.cpp /Fe:Probe64.exe /link dinput8.lib dxguid.lib
if errorlevel 1 goto failed
cl /nologo /std:c++17 /EHsc /MT /O2 /utf-8 /DUNICODE ..\..\Visibility\main.cpp /Fe:AB9-Visibility.exe /link /SUBSYSTEM:WINDOWS dinput8.lib dxguid.lib shell32.lib advapi32.lib user32.lib gdi32.lib
if errorlevel 1 goto failed
popd
endlocal
call "%VSROOT%\Common7\Tools\VsDevCmd.bat" -arch=x86 -host_arch=x64
if errorlevel 1 goto failed
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1"
if errorlevel 1 goto failed
echo Build and simulated tests passed. See Rebuilt-x86. Nothing was installed.
pause
exit /b 0
:missing
echo Install VS 2022 Desktop development with C++ and a Windows SDK.
:failed
echo Build incomplete. Read START-HERE.md and the build logs.
pause
exit /b 1
