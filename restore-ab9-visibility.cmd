@echo off
setlocal EnableExtensions DisableDelayedExpansion
title ShiftLab AB9 - Recovery and controller removal
echo Close games, controller tools and SimHub, including its tray icon.
echo Run under your usual Windows account. Your profiles and plugin files stay in place.
echo.
echo   1   Restore physical AB9 visibility only
echo   2   Remove the ShiftLab AB9 virtual controller only
echo   3   Do both
echo   Q   Quit
echo.
echo For physical recovery, power on the MOZA AB9 in Flight mode.
echo For controller removal, disable ShiftLab in SimHub before exiting.
choice /C 123Q /N /M "Choose 1, 2, 3 or Q: "
set "SL_MODE=%errorlevel%"
if "%SL_MODE%"=="4" exit /b 0
if not "%SL_MODE%"=="1" if not "%SL_MODE%"=="2" if not "%SL_MODE%"=="3" exit /b 1
set "SL_SCRIPT=%~f0"
set "SL_DLL=%~dp0Install-x86\ShiftLabNative.dll"
set "ps=%SystemRoot%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%ps%" set "ps=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
"%ps%" -NoProfile -Command "$src=[IO.File]::ReadAllText($env:SL_SCRIPT); $run=[scriptblock]::Create(($src -split '(?m)^#RECOVERY\r?$',2)[1]); . $run"
set "result=%errorlevel%"
pause
exit /b %result%
#RECOVERY
$ErrorActionPreference='Stop'

function Assert-SimHubClosed {
    if (Get-Process -Name SimHubWPF,SimHub -ErrorAction SilentlyContinue) {
        throw 'Exit SimHub, including its tray icon, then retry.'
    }
}

function Restore-PhysicalAB9 {
    $dll=$env:SL_DLL
    if (!(Test-Path -LiteralPath $dll -PathType Leaf)) { throw 'Extract the whole ZIP and keep Install-x86 beside this script.' }
    Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
public static class ShiftLabRecovery {
    [DllImport(@"$dll", CallingConvention=CallingConvention.Cdecl)]
    public static extern int SlRestoreAB9();
}
"@
    switch ([ShiftLabRecovery]::SlRestoreAB9()) {
        10 { Write-Host 'Verified. The physical AB9 is visible to DirectInput.'; return }
        15 { throw 'Original settings verified. Connect the AB9 in Flight mode and rerun option 1 to verify visibility.' }
        17 { throw 'No valid ShiftLab backup. Physical settings left alone.' }
        default { throw "Physical visibility unconfirmed (result $_). Check the connection and close controller tools." }
    }
}

function Find-SimHubFolder {
    foreach ($base in @(${env:ProgramFiles(x86)},$env:ProgramW6432,$env:ProgramFiles)) {
        if ($base -and (Test-Path -LiteralPath "$base\SimHub\SimHubWPF.exe" -PathType Leaf)) { return "$base\SimHub" }
    }
    $path=(Read-Host 'Enter the SimHub folder containing SimHubWPF.exe').Trim().Trim('"')
    if (!$path -or ![IO.Path]::IsPathRooted($path) -or !(Test-Path -LiteralPath "$path\SimHubWPF.exe" -PathType Leaf)) {
        throw 'SimHub installation not found. Run this before uninstalling SimHub.'
    }
    return $path
}

function Get-SlotDevices {
    [HidSharp.DeviceList]::Local.GetHidDevices() | Where-Object { $_.VendorID -eq 0x8888 -and $_.ProductID -eq 0x9784 }
}

function Test-ShiftLabSlot {
    $devices=@(Get-SlotDevices)
    if (!$devices.Count) { return $false }
    $key='HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\MediaProperties\PrivateProperties\Joystick\OEM\VID_8888&PID_9784'
    $name=[Microsoft.Win32.Registry]::GetValue($key,'OEMName',$null)
    if ($name -cne 'ShiftLab AB9') { throw 'Slot 4 registration does not match ShiftLab AB9. Nothing removed.' }
    foreach ($device in $devices) {
        if ($device.GetProductName() -cne 'ShiftLab AB9') { throw 'Slot 4 device name does not match ShiftLab AB9. Nothing removed.' }
    }
    return $true
}

function Remove-ShiftLabController {
    $folder=Find-SimHubFolder
    $tool="$folder\VirtualControllers\SimHubVirtualControllers.exe"
    if (!(Test-Path -LiteralPath $tool -PathType Leaf)) { throw 'SimHub virtual controller utility missing. Repair SimHub and retry.' }
    [void][Reflection.Assembly]::LoadFrom("$folder\HidSharp.dll")
    if (!(Test-ShiftLabSlot)) { Write-Host 'No active controller detected in slot 4. Nothing removed.'; return }
    Write-Host 'Remove ShiftLab AB9 from SimHub slot 4? Other slots and the shared driver stay installed.'
    Write-Host 'Re-enabling ShiftLab may require installing the controller again and rebinding gears.'
    Write-Host "Windows may ask for approval to run $tool"
    if ((Read-Host 'Type Y to remove the virtual controller').Trim() -ne 'Y') { Write-Host 'Removal cancelled.'; return }
    Assert-SimHubClosed
    if (!(Test-ShiftLabSlot)) { throw 'The controller disappeared. No removal requested.' }
    $process=Start-Process -FilePath $tool -WorkingDirectory (Split-Path -Parent $tool) -ArgumentList 'apply 4=' -Verb RunAs -Wait -PassThru
    if ($process.ExitCode -eq 3010) { Write-Host 'Restart Windows to finish removing the virtual controller. Then reopen joy.cpl.'; return }
    if ($process.ExitCode -ne 0) { throw "SimHub could not complete removal (code $($process.ExitCode))." }
    for ($i=0; $i -lt 10; $i++) {
        Start-Sleep -Milliseconds 300
        if (@(Get-SlotDevices).Count -eq 0) { Write-Host 'ShiftLab AB9 removed. Reopen joy.cpl to refresh the list.'; return }
    }
    throw 'Slot 4 is still detected. Restart Windows and check joy.cpl before retrying.'
}

$failed=0
if ([IntPtr]::Size -ne 4) { Write-Host '32-bit Windows PowerShell is required.'; exit 1 }
if ($env:SL_MODE -in '1','3') {
    try { Assert-SimHubClosed; Restore-PhysicalAB9 }
    catch { Write-Host $_.Exception.Message; Write-Host "Report if available: $env:LOCALAPPDATA\ShiftLab-AB9-Visibility\AB9-report.txt"; $failed=1 }
}
if ($env:SL_MODE -in '2','3') {
    try { Assert-SimHubClosed; Remove-ShiftLabController }
    catch { Write-Host "Controller removal incomplete. $($_.Exception.Message)"; $failed=1 }
}
exit $failed
