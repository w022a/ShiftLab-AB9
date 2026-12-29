$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if (!$env:SimHubDir) {
    $env:SimHubDir=@("${env:ProgramFiles(x86)}\SimHub","$env:ProgramFiles\SimHub","$PSScriptRoot\Plugin\refs") |
        Where-Object { (Test-Path "$_\SimHub.Plugins.dll") -and (Test-Path "$_\GameReaderCommon.dll") } |
        Select-Object -First 1
}
if (!$env:SimHubDir -or !(Test-Path "$env:SimHubDir\GameReaderCommon.dll") -or !(Test-Path "$env:SimHubDir\SimHub.Plugins.dll")) {
    throw 'Set SimHubDir to your SimHub installation folder first. Both reference assemblies are required.'
}
if ($env:VSCMD_ARG_TGT_ARCH -ne 'x86') { throw 'Use BUILD_WINDOWS.cmd' }
New-Item -Force -ItemType Directory Rebuilt-x86 | Out-Null
Push-Location Rebuilt-x86
try {
    & cl.exe /nologo /EHsc /std:c++17 /MT /O2 /utf-8 ..\Visibility\probe.cpp /Fe:AB9Visibility\Probe32.exe /link dinput8.lib dxguid.lib
    if ($LASTEXITCODE) {throw '32-bit probe build failed'}
    & cl.exe /nologo /EHsc /std:c++17 /MT /O2 /utf-8 ..\Native\Test.cpp /Fe:Geometry.exe
    if ($LASTEXITCODE) {throw 'Geometry build failed'}
    & .\Geometry.exe
    if ($LASTEXITCODE) {throw 'Geometry checks failed'}
    & cl.exe /nologo /EHsc /std:c++17 /MT /O2 /utf-8 ..\Native\DriverTest.cpp /Fe:DriverTest.exe
    if ($LASTEXITCODE) {throw 'Driver simulation build failed'}
    & .\DriverTest.exe
    if ($LASTEXITCODE) {throw 'Driver simulation failed'}
    & cl.exe /nologo /EHsc /std:c++17 /MT /O2 /utf-8 /LD ..\Native\Engine.cpp /link /MACHINE:X86 /OUT:ShiftLabNative.dll dinput8.lib dxguid.lib user32.lib winmm.lib
    if ($LASTEXITCODE) {throw 'Native compilation failed'}
} finally { Pop-Location }
& dotnet.exe run --project Tests -c Release
if ($LASTEXITCODE) {throw 'Managed checks failed'}
& dotnet.exe build Plugin -c Release
if ($LASTEXITCODE) {throw 'Plugin compilation failed'}
$templates = if (Test-Path 'DashTemplates') { 'DashTemplates' } else { 'Install-x86\DashTemplates' }
Copy-Item $templates Rebuilt-x86 -Recurse -Force
Copy-Item Plugin\bin\Release\net48\ShiftLab.dll Rebuilt-x86 -Force
& "$env:SystemRoot\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File .\Verify.ps1 -Rebuilt
if ($LASTEXITCODE) {throw 'Verification failed'}
