$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$refs='SimHub.Plugins.dll','GameReaderCommon.dll','BA63Driver.dll','HidSharp.dll'
$folders=if ($env:SimHubDir) { $env:SimHubDir } else {
    "${env:ProgramFiles(x86)}\SimHub","$env:ProgramFiles\SimHub","$PSScriptRoot\Plugin\refs"
}
foreach ($folder in $folders) {
    $missing=@($refs | Where-Object { !(Test-Path -LiteralPath (Join-Path $folder $_) -PathType Leaf) })
    if ($missing.Count -eq 0) { $env:SimHubDir=$folder; break }
}
if ($missing.Count) { throw "Set SimHubDir to your SimHub installation. Missing in $folder - $($missing -join ', ')" }
if ($env:VSCMD_ARG_TGT_ARCH -ne 'x86') {throw 'Use BUILD_WINDOWS.cmd'}
$out='Rebuilt-x86'
New-Item -Force -ItemType Directory "$out/checks" | Out-Null
$flags='/nologo','/EHsc','/std:c++17','/MT','/O2','/utf-8','/INative/Physics','/INative/DirectInput','/INative/Visibility'
foreach ($test in Get-ChildItem Tests/Native/*.cpp) {
    $name=$test.BaseName
    Write-Host "Testing $name"
    & cl.exe @flags /ITests/Native $test.FullName "/Fo$out/checks/$name.obj" "/Fe$out/checks/$name.exe"
    if ($LASTEXITCODE) {throw "$name compilation failed"}
    & "$out/checks/$name.exe" > "$out/checks/$name.log"
    if ($LASTEXITCODE) {throw "$name failed"}
}
& cl.exe @flags /LD Native/DirectInput/Engine.cpp Native/Visibility/Visibility.cpp "/Fo$out/" /link /MACHINE:X86 "/OUT:$out/ShiftLabNative.dll" dinput8.lib dxguid.lib user32.lib winmm.lib shell32.lib advapi32.lib
if ($LASTEXITCODE) {throw 'Native build failed'}
foreach ($suite in 'Core','Lifecycle') {
    & dotnet.exe run --project "Tests/Managed/$suite" -c Release
    if ($LASTEXITCODE) {throw "$suite tests failed"}
}
& ./Tests/Recovery.ps1
& dotnet.exe build Plugin -c Release
if ($LASTEXITCODE) {throw 'Plugin build failed'}
Copy-Item Plugin/bin/Release/net48/ShiftLab.dll $out -Force
& "$env:SystemRoot\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File .\Verify.ps1
if ($LASTEXITCODE) {throw 'Verification failed'}
& .\Package.ps1
