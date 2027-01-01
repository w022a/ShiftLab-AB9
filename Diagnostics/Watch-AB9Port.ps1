# ShiftLab AB9 port diagnostic. No changes to the AB9, its driver or running applications.
# With no arguments, identify the device only. Optional polling requires Microsoft's Handle.
[CmdletBinding()]
param([string]$HandlePath, [ValidateRange(1,600)][int]$Seconds=90)
$ErrorActionPreference='Stop'
$devices=@(Get-PnpDevice -PresentOnly -Class Ports | Where-Object {
    $_.InstanceId -like 'USB\VID_346E&PID_1000&MI_00\*'
})
if($devices.Count -ne 1){throw "Expected one connected AB9 serial interface, found $($devices.Count)."}
$id=$devices[0].InstanceId
$port=(Get-ItemProperty -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Enum\$id\Device Parameters" -Name PortName).PortName
if($port -notmatch '^COM[0-9]+$'){throw 'No AB9 COM number.'}
function Get-AB9Target {
    $map=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('HARDWARE\DEVICEMAP\SERIALCOMM')
    if($null -eq $map){throw 'Serial device mapping unavailable.'}
    try {
        $names=@($map.GetValueNames() | Where-Object { $map.GetValue($_) -eq $port })
        if($names.Count -ne 1){throw 'Serial mapping changed. Stop and check the device.'}
        return $names[0]
    } finally { $map.Dispose() }
}
$target=Get-AB9Target
Write-Host "AB9 $port maps to $target"
if(!$HandlePath){Write-Host 'Mapping only. See TEST-PLAN.md for the optional owner check.';return}
$exe=(Get-Item -LiteralPath $HandlePath).FullName
if([IO.Path]::GetFileName($exe) -notmatch '^handle(64a?)?\.exe$'){throw 'Select Handle from Microsoft Sysinternals.'}
$sig=Get-AuthenticodeSignature -LiteralPath $exe
if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation,'){
    throw 'A valid Microsoft signature is required.'
}
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'The optional Handle query requires elevated PowerShell.'}
$log=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) ('ShiftLab-AB9-Port-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+'.txt')
Write-Host "Writing $log. Ctrl+C stops sampling."
$until=[DateTime]::UtcNow.AddSeconds($Seconds)
do {
    if((Get-AB9Target) -ne $target){throw 'Device mapping changed. End of capture.'}
    $stamp=[DateTimeOffset]::Now.ToString('o')
    $deviceName=($target -split '\\')[-1]
    $lines=@(& $exe -a $deviceName 2>&1)
    $owners=@($lines | Where-Object { $_ -match ([regex]::Escape($target)+'(?![0-9])') -and $_ -match 'pid:\s*\d+' })
    if(!$owners.Count){
        if(($lines -join ' ') -match 'No matching handles'){$owners=@('No matching handle observed')}
        else{$owners=@('Inconclusive query - check Handle manually')}
    }
    foreach($owner in $owners){
        $row="$stamp $port $owner"
        Write-Host $row
        Add-Content -LiteralPath $log -Value $row -Encoding UTF8
    }
    Start-Sleep -Milliseconds 1000
} while([DateTime]::UtcNow -lt $until)
